using System.Collections.Concurrent;
using System.Diagnostics;
using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Eqlio.Core.Ai;

/// <summary>Settings of the <c>Ai</c> configuration section.</summary>
public sealed class AiOptions
{
    public const string Section = "Ai";

    /// <summary>The wait before the first retry; it doubles with each further one.</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>The longest wait between two attempts, also when a provider asks for a longer one.</summary>
    public TimeSpan MaxRetryDelay { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How long the API waits for the worker to check a suggested fix before showing it unchecked.</summary>
    public TimeSpan FixCheckTimeout { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>How often the API looks whether the worker has checked a fix.</summary>
    public TimeSpan FixCheckPollInterval { get; set; } = TimeSpan.FromMilliseconds(300);
}

/// <summary>No model is set for the task, so the feature is switched off.</summary>
public sealed class AiNotConfiguredException(AiTask task)
    : Exception($"No AI model is set for the task '{task}'.")
{
    public AiTask Task { get; } = task;
}

/// <summary>The provider could not be reached or answered with an error, after every attempt.</summary>
public sealed class AiRequestFailedException(string message) : Exception(message);

/// <summary>A model's answer to a task, the tools it asked for, and where it came from.</summary>
public record AiResult(
    string Text, Guid ProviderId, string Model, int? InputTokens, int? OutputTokens, IReadOnlyList<AiToolCall>? ToolCalls = null);

/// <summary>The outcome of a connection test.</summary>
/// <param name="Models">The models the provider lists; null when listing failed.</param>
/// <param name="Reply">The model's answer, when a model was given.</param>
public record AiTestResult(bool Ok, IReadOnlyList<string>? Models, string? Reply, string? Error, int DurationMs);

/// <summary>Limits how many requests run against each provider at once.</summary>
public sealed class AiConcurrency
{
    private readonly ConcurrentDictionary<Guid, (int Limit, SemaphoreSlim Gate)> gates = new();

    public SemaphoreSlim For(AiProvider provider) =>
        gates.AddOrUpdate(
            provider.Id,
            _ => (provider.MaxConcurrency, new SemaphoreSlim(provider.MaxConcurrency)),
            (_, current) => current.Limit == provider.MaxConcurrency
                ? current
                : (provider.MaxConcurrency, new SemaphoreSlim(provider.MaxConcurrency))).Gate;
}

/// <summary>
/// Sends prompts to the model chosen for each task, with the provider's time-out, retries and concurrency limit,
/// and records every request's outcome and token counts. Makes no request at all while no model is set.
/// </summary>
public sealed class AiService(
    EqlioDbContext db,
    IHttpClientFactory httpClients,
    SecretProtector secrets,
    AiConcurrency concurrency,
    IOptions<AiOptions> options,
    TimeProvider time,
    ILogger<AiService> logger)
{
    public const string HttpClientName = "Eqlio.Ai";

    /// <summary>The tasks that have a model, and so are switched on.</summary>
    public async Task<IReadOnlySet<AiTask>> EnabledTasksAsync(CancellationToken cancellationToken) =>
        (await db.AiTaskModels.AsNoTracking().Select(model => model.Task).ToListAsync(cancellationToken)).ToHashSet();

    /// <summary>Asks the model set for <paramref name="task"/>.</summary>
    /// <exception cref="AiNotConfiguredException">No model is set for the task.</exception>
    /// <exception cref="AiRequestFailedException">Every attempt failed.</exception>
    public async Task<AiResult> CompleteAsync(AiTask task, AiPrompt prompt, CancellationToken cancellationToken)
    {
        var (setting, provider) = await ModelAsync(task, cancellationToken);
        var endpoint = Endpoint(provider);
        var protocol = AiProtocol.For(provider.Kind);
        var outcome = await RunAsync(
            provider, endpoint, task, setting.Model,
            token => protocol.CompleteAsync(Http(), endpoint, setting.Model, prompt, token),
            completion => (completion.InputTokens, completion.OutputTokens),
            cancellationToken);

        return outcome.Value is { } answer
            ? new AiResult(answer.Text, provider.Id, setting.Model, answer.InputTokens, answer.OutputTokens)
            : throw new AiRequestFailedException(outcome.Error!);
    }

    /// <summary>The model set for <paramref name="task"/>, with its provider.</summary>
    /// <exception cref="AiNotConfiguredException">No model is set for the task.</exception>
    public async Task<(AiTaskModel Setting, AiProvider Provider)> ModelAsync(AiTask task, CancellationToken cancellationToken)
    {
        var setting = await db.AiTaskModels
            .AsNoTracking()
            .Include(model => model.Provider)
            .FirstOrDefaultAsync(model => model.Task == task, cancellationToken);
        return setting?.Provider is { } provider ? (setting, provider) : throw new AiNotConfiguredException(task);
    }

    /// <summary>
    /// Asks the model set for <paramref name="task"/> for a streamed answer, handing each piece of text to
    /// <paramref name="onText"/> as it arrives. An attempt is retried only while no text has been handed on; once
    /// some has, a failure ends the request.
    /// </summary>
    /// <exception cref="AiNotConfiguredException">No model is set for the task.</exception>
    /// <exception cref="AiRequestFailedException">Every attempt failed, or the stream broke off.</exception>
    /// <param name="userId">The person the request is made for, recorded with its usage.</param>
    public async Task<AiResult> StreamAsync(
        AiTask task, AiPrompt prompt, Func<string, Task> onText, CancellationToken cancellationToken, Guid? userId = null)
    {
        var (setting, provider) = await ModelAsync(task, cancellationToken);
        var endpoint = Endpoint(provider);
        var protocol = AiProtocol.For(provider.Kind);
        var emitted = false;

        async Task<AiCompletion> Attempt(CancellationToken token)
        {
            try
            {
                return await protocol.StreamAsync(
                    Http(),
                    endpoint,
                    setting.Model,
                    prompt,
                    piece =>
                    {
                        emitted = true;
                        return onText(piece);
                    },
                    token);
            }
            catch (IOException exception) when (!cancellationToken.IsCancellationRequested)
            {
                throw new AiProviderException($"The connection broke off: {exception.Message}", transient: !emitted);
            }
            catch (Exception exception) when (emitted
                && !cancellationToken.IsCancellationRequested
                && exception is OperationCanceledException or HttpRequestException or AiProviderException { Transient: true })
            {
                // Part of the answer has been shown; a retry would repeat it.
                throw new AiProviderException(
                    exception is OperationCanceledException
                        ? $"The answer was not finished within {provider.TimeoutSeconds} seconds."
                        : exception.Message,
                    transient: false);
            }
        }

        var outcome = await RunAsync(
            provider, endpoint, task, setting.Model,
            Attempt,
            completion => (completion.InputTokens, completion.OutputTokens),
            cancellationToken,
            userId);

        return outcome.Value is { } answer
            ? new AiResult(answer.Text, provider.Id, setting.Model, answer.InputTokens, answer.OutputTokens, answer.ToolCalls)
            : throw new AiRequestFailedException(outcome.Error!);
    }

    /// <summary>
    /// Lists the provider's models and, when <paramref name="model"/> is given, asks it for a one-word answer.
    /// </summary>
    public async Task<AiTestResult> TestAsync(AiProvider provider, string? model, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        AiEndpoint endpoint;
        try
        {
            endpoint = Endpoint(provider);
        }
        catch (AiRequestFailedException exception)
        {
            return new AiTestResult(false, null, null, exception.Message, Elapsed(started));
        }

        var protocol = AiProtocol.For(provider.Kind);
        var listed = await RunAsync(
            provider, endpoint, task: null, model: null,
            token => protocol.ListModelsAsync(Http(), endpoint, token),
            _ => (null, null),
            cancellationToken);

        if (string.IsNullOrWhiteSpace(model))
        {
            return new AiTestResult(listed.Value is not null, listed.Value, null, listed.Error, Elapsed(started));
        }

        // Some servers have no model list; the answer of the model decides.
        var prompt = new AiPrompt(null, [AiMessage.User("Reply with the single word OK.")], MaxTokens: 16);
        var answered = await RunAsync(
            provider, endpoint, task: null, model.Trim(),
            token => protocol.CompleteAsync(Http(), endpoint, model.Trim(), prompt, token),
            completion => (completion.InputTokens, completion.OutputTokens),
            cancellationToken);
        return new AiTestResult(
            answered.Value is not null, listed.Value, answered.Value?.Text.Trim(), answered.Error, Elapsed(started));
    }

    private AiEndpoint Endpoint(AiProvider provider)
    {
        string? key = null;
        if (provider.ApiKeyCipher is { } cipher)
        {
            key = secrets.TryUnprotect(cipher)
                ?? throw new AiRequestFailedException(
                    $"The API key of '{provider.Name}' cannot be decrypted; enter it again.");
        }

        return new AiEndpoint(provider.BaseUrl, key);
    }

    private HttpClient Http() => httpClients.CreateClient(HttpClientName);

    private sealed record Outcome<T>(T? Value, string? Error)
        where T : class;

    private async Task<Outcome<T>> RunAsync<T>(
        AiProvider provider,
        AiEndpoint endpoint,
        AiTask? task,
        string? model,
        Func<CancellationToken, Task<T>> call,
        Func<T, (int? Input, int? Output)> tokens,
        CancellationToken cancellationToken,
        Guid? userId = null)
        where T : class
    {
        var startedAt = time.GetUtcNow();
        var started = Stopwatch.GetTimestamp();
        var attempts = 0;
        T? value = null;
        string? error = null;

        var gate = concurrency.For(provider);
        await gate.WaitAsync(cancellationToken);
        try
        {
            var delay = options.Value.RetryDelay;
            while (true)
            {
                attempts++;
                TimeSpan? retryAfter = null;
                bool transient;
                using (var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    attempt.CancelAfter(TimeSpan.FromSeconds(provider.TimeoutSeconds));
                    try
                    {
                        value = await call(attempt.Token);
                        error = null;
                        break;
                    }
                    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                    {
                        error = $"No answer within {provider.TimeoutSeconds} seconds.";
                        transient = true;
                    }
                    catch (HttpRequestException exception)
                    {
                        error = $"Could not connect: {exception.Message}";
                        transient = true;
                    }
                    catch (AiProviderException exception)
                    {
                        error = exception.Message;
                        transient = exception.Transient;
                        retryAfter = exception.RetryAfter;
                    }
                    catch (Exception exception) when (exception is InvalidOperationException or FormatException)
                    {
                        error = "The answer was not in the expected form.";
                        transient = false;
                    }
                }

                if (!transient || attempts > provider.MaxRetries)
                {
                    break;
                }

                var wait = retryAfter is { } asked && asked > delay ? asked : delay;
                await Task.Delay(wait < options.Value.MaxRetryDelay ? wait : options.Value.MaxRetryDelay, time, cancellationToken);
                delay *= 2;
            }
        }
        finally
        {
            gate.Release();
        }

        error = error is null ? null : Clean(error, endpoint.ApiKey);
        var (input, output) = value is null ? (null, null) : tokens(value);
        db.AiUsages.Add(new AiUsage
        {
            ProviderId = provider.Id,
            ProviderName = provider.Name,
            UserId = userId,
            Task = task,
            Model = model,
            StartedAt = startedAt,
            DurationMs = Elapsed(started),
            Attempts = attempts,
            Succeeded = value is not null,
            InputTokens = input,
            OutputTokens = output,
            Error = error,
        });
        await db.SaveChangesAsync(CancellationToken.None);

        if (error is not null)
        {
            logger.LogWarning(
                "AI request to {Provider} ({Model}) failed after {Attempts} attempt(s): {Error}",
                provider.Name, model ?? "model list", attempts, error);
        }

        return new Outcome<T>(value, error);
    }

    private static int Elapsed(long started) => (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds;

    /// <summary>The message without the API key, should a provider echo it, and no longer than a usage row holds.</summary>
    private static string Clean(string message, string? apiKey)
    {
        if (!string.IsNullOrEmpty(apiKey))
        {
            message = message.Replace(apiKey, "[hidden]", StringComparison.Ordinal);
        }

        return message.Length <= AiUsage.ErrorMaxLength ? message : message[..(AiUsage.ErrorMaxLength - 1)] + "…";
    }
}
