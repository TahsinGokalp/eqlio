using Eqlio.Core.SignLanguage;

namespace Eqlio.Tests.SignLanguage;

public sealed class SignLanguageFileTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void An_mp4_file_is_told_by_its_bytes_and_its_length_read_from_the_movie_header(int version)
    {
        var info = Read(SampleVideos.Mp4(12.5, version: version));

        Assert.NotNull(info);
        Assert.Equal(("video/mp4", "mp4"), (info.ContentType, info.Extension));
        Assert.Equal(12.5, info.DurationSeconds);
    }

    [Fact]
    public void A_webm_file_gives_its_length_in_its_info_element_and_a_recorded_one_may_give_none()
    {
        var info = Read(SampleVideos.Webm(4));
        Assert.Equal(("video/webm", "webm", 4.0), (info!.ContentType, info.Extension, info.DurationSeconds));

        var recorded = Read(SampleVideos.Webm(null));
        Assert.Equal(("video/webm", (double?)null), (recorded!.ContentType, recorded.DurationSeconds));
    }

    [Theory]
    [InlineData("avif")]
    [InlineData("heic")]
    [InlineData("qt  ")]
    public void Images_and_quicktime_files_in_the_same_container_are_refused(string brand) =>
        Assert.Null(Read(SampleVideos.Mp4(3, brand)));

    [Fact]
    public void Other_files_are_refused()
    {
        Assert.Null(Read([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 0]));
        Assert.Null(Read("<!doctype html><html></html>"u8.ToArray()));
        Assert.Null(Read([1, 2, 3]));

        // A Matroska file that is not WebM, and an MP4 header without a movie header.
        var matroska = SampleVideos.Webm(2);
        "matr"u8.CopyTo(matroska.AsSpan(8));
        Assert.Null(Read(matroska));
        Assert.Null(Read(SampleVideos.Mp4(2)[..60]));
    }

    [Theory]
    [InlineData("https://Example.COM/", "https://example.com/")]
    [InlineData("https://example.com:443/about/", "https://example.com/about")]
    [InlineData("http://example.com:8080/a/b?x=1#part", "http://example.com:8080/a/b?x=1")]
    [InlineData("https://bücher.example/", "https://xn--bcher-kva.example/")]
    public void Addresses_are_compared_without_case_default_port_fragment_or_trailing_slash(string value, string expected) =>
        Assert.Equal(expected, SignLanguageUrls.Normalize(value));

    [Theory]
    [InlineData("ftp://example.com/")]
    [InlineData("/about")]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    public void Only_absolute_web_addresses_are_accepted(string value) => Assert.Null(SignLanguageUrls.Normalize(value));

    private static VideoFileInfo? Read(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        return SignLanguageFile.Read(stream);
    }
}
