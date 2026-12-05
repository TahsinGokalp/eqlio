using System.Buffers.Binary;
using System.IO.Compression;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Eqlio.Scanner.Keyboard;

namespace Eqlio.Tests.Keyboard;

public sealed class KeyboardRulesTests
{
    [Fact]
    public void The_keyboard_rules_fit_the_rule_catalog_and_have_texts_in_every_language()
    {
        Assert.Equal(
            ["keyboard-focus-obscured", "keyboard-focus-order", "keyboard-focus-visible", "keyboard-skip-link", "keyboard-trap", "keyboard-unreachable"],
            KeyboardRules.Ids.Order(StringComparer.Ordinal));

        var build = RuleCatalogBuilder.Build("4.14.0", KeyboardRules.Rules, DateTimeOffset.UnixEpoch);
        Assert.Empty(build.Problems);
        var criteria = build.Catalog.Rules.ToDictionary(r => r.RuleId, r => string.Join(",", r.Criteria));
        Assert.Equal("2.4.7", criteria[KeyboardRules.FocusVisible]);
        Assert.Equal("2.4.11", criteria[KeyboardRules.FocusObscured]);
        Assert.Equal("2.1.2", criteria[KeyboardRules.Trap]);
        Assert.Equal("2.4.1", criteria[KeyboardRules.SkipLink]);
        Assert.Equal("2.4.3", criteria[KeyboardRules.FocusOrder]);
        Assert.Equal("2.1.1", criteria[KeyboardRules.Unreachable]);
        Assert.All(build.Catalog.Rules, rule => Assert.True(rule.EnabledByDefault && rule.Runnable && !rule.BestPractice));

        // Run only for the WCAG version that has the criterion.
        var obscured = build.Catalog.Rules.Single(r => r.RuleId == KeyboardRules.FocusObscured);
        Assert.True(RuleSelection.Runs(obscured, "2.2", "AA"));
        Assert.False(RuleSelection.Runs(obscured, "2.1", "AA"));
        Assert.False(RuleSelection.Runs(build.Catalog.Rules.Single(r => r.RuleId == KeyboardRules.FocusVisible), "2.2", "A"));

        foreach (var rule in KeyboardRules.Rules)
        {
            foreach (var language in Eqlio.Core.Localization.InterfaceLanguages.All.Where(l => l != "en"))
            {
                Assert.Null(RuleTexts.Help(language, rule.Id, rule.Help).Lang);
                Assert.Null(RuleTexts.Description(language, rule.Id, rule.Description!).Lang);
            }

            Assert.Contains(rule.Id, RuleTexts.RulesWithHelpPage);
        }
    }

    [Fact]
    public void The_criteria_the_keyboard_rules_check_are_partly_covered()
    {
        foreach (var number in new[] { "2.1.1", "2.1.2", "2.4.1", "2.4.3", "2.4.7", "2.4.11" })
        {
            Assert.Equal(WcagAutomation.Partial, WcagCatalog.Find(number)!.Automation);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Screenshots_are_read_with_every_row_filter(byte filter)
    {
        var pixels = Pixels(5, 4, (x, y) => ((byte)(x * 40), (byte)(y * 50), (byte)(x * y * 9), (byte)(200 + x)));
        var (width, height, rgba) = PngPixels.Decode(Png(5, 4, pixels, filter, alpha: true));
        Assert.Equal((5, 4), (width, height));
        Assert.Equal(pixels, rgba);

        var (_, _, rgb) = PngPixels.Decode(Png(5, 4, pixels, filter, alpha: false));
        Assert.Equal(255, rgb[3]);
        Assert.Equal(pixels[4..7], rgb[4..7]);
    }

    [Fact]
    public void Changed_pixels_are_counted_above_a_small_tolerance()
    {
        var plain = Pixels(10, 10, (_, _) => (255, 255, 255, 255));
        var ringed = Pixels(10, 10, (x, y) => x == 0 || y == 0 ? ((byte)0, (byte)0, (byte)200, (byte)255) : ((byte)255, (byte)255, (byte)255, (byte)255));
        var noise = Pixels(10, 10, (_, _) => (250, 252, 255, 255));

        Assert.Equal(0, PngPixels.ChangedPixels(Png(10, 10, plain, 1, true), Png(10, 10, plain, 4, true)));
        Assert.Equal(19, PngPixels.ChangedPixels(Png(10, 10, plain, 0, true), Png(10, 10, ringed, 0, true)));
        Assert.Equal(0, PngPixels.ChangedPixels(Png(10, 10, plain, 0, true), Png(10, 10, noise, 0, true)));
        Assert.Throws<InvalidDataException>(() => PngPixels.Decode([1, 2, 3]));
    }

    [Fact]
    public void A_jump_back_up_the_page_is_found_but_not_one_to_fixed_content()
    {
        var walk = new KeyboardWalk
        {
            ViewportHeight = 800,
            Stops =
            [
                Stop(1, y: 100),
                Stop(2, y: 1500),
                Stop(3, y: 20, isFixed: true),
                Stop(4, y: 1600),
                Stop(5, y: 300),
                Stop(6, y: 900),
            ],
        };

        Assert.Equal([4], KeyboardFindings.BackwardJumps(walk));
    }

    private static KeyboardStop Stop(int number, int y, bool isFixed = false) => new(
        number, $"a:nth-of-type({number})", "a", "Link", 10, y, 100, 20, isFixed, null,
        KeyboardFocusVisibility.Visible, null, KeyboardObscured.No);

    private static byte[] Pixels(int width, int height, Func<int, int, (byte R, byte G, byte B, byte A)> colour)
    {
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var (r, g, b, a) = colour(x, y);
                var i = (y * width + x) * 4;
                (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (r, g, b, a);
            }
        }

        return pixels;
    }

    /// <summary>A PNG of the pixels, every row with the given filter; without alpha the colours only.</summary>
    private static byte[] Png(int width, int height, byte[] rgba, byte filter, bool alpha)
    {
        var channels = alpha ? 4 : 3;
        var stride = width * channels;
        var raw = new byte[height * stride];
        for (int i = 0, j = 0; i < rgba.Length; i += 4)
        {
            for (var c = 0; c < channels; c++)
            {
                raw[j++] = rgba[i + c];
            }
        }

        var filtered = new MemoryStream();
        for (var y = 0; y < height; y++)
        {
            filtered.WriteByte(filter);
            for (var x = 0; x < stride; x++)
            {
                int value = raw[y * stride + x];
                int left = x >= channels ? raw[y * stride + x - channels] : 0;
                int up = y > 0 ? raw[(y - 1) * stride + x] : 0;
                int upLeft = y > 0 && x >= channels ? raw[(y - 1) * stride + x - channels] : 0;
                int predicted = filter switch
                {
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => Paeth(left, up, upLeft),
                    _ => 0,
                };
                filtered.WriteByte((byte)(value - predicted));
            }
        }

        var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            zlib.Write(filtered.ToArray());
        }

        var png = new MemoryStream();
        png.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8;
        header[9] = (byte)(alpha ? 6 : 2);
        Chunk(png, "IHDR", header);
        Chunk(png, "IDAT", compressed.ToArray());
        Chunk(png, "IEND", []);
        return png.ToArray();

        static void Chunk(Stream stream, string type, byte[] body)
        {
            var length = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(length, body.Length);
            stream.Write(length);
            stream.Write(System.Text.Encoding.ASCII.GetBytes(type));
            stream.Write(body);
            stream.Write(new byte[4]); // The reader does not check the CRC.
        }

        static int Paeth(int a, int b, int c)
        {
            var p = a + b - c;
            var pa = Math.Abs(p - a);
            var pb = Math.Abs(p - b);
            var pc = Math.Abs(p - c);
            return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
        }
    }
}
