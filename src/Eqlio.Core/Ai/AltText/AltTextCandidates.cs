using System.Text.RegularExpressions;
using Eqlio.Core.Scans;

namespace Eqlio.Core.Ai.AltText;

/// <summary>Picks the images of a page whose text alternative is missing or looks wrong, from the page's inventory.</summary>
public static partial class AltTextCandidates
{
    /// <summary>An alternative longer than this is offered for a shorter one.</summary>
    public const int TooLongLength = 150;

    /// <summary>Alternatives that say nothing about an image, lower case, in the interface languages and common placeholders.</summary>
    private static readonly HashSet<string> GenericWords = new(StringComparer.Ordinal)
    {
        "image", "img", "picture", "pic", "photo", "photograph", "graphic", "icon", "banner", "placeholder",
        "untitled", "spacer", "blank", "alt", "alt text", "alttext", "image description", "description", "thumbnail",
        "resim", "görsel", "gorsel", "fotoğraf", "fotograf", "foto", "simge", "ikon", "görüntü", "resim açıklaması",
        "bild", "grafik", "symbol", "abbildung", "platzhalter", "bildbeschreibung", "logo image",
        "photographie", "illustration", "graphique", "icône", "icone", "bannière", "banniere", "vignette",
        "sans titre", "description de l image", "texte alternatif",
        "imagen", "fotografía", "fotografia", "gráfico", "grafico", "icono", "ícono", "sin título", "sin titulo",
        "descripción de la imagen", "descripcion de la imagen", "texto alternativo", "miniatura",
        "obraz", "obrazek", "zdjęcie", "zdjecie", "grafika", "ikona", "ikonka", "baner", "miniaturka", "bez tytułu",
        "bez tytulu", "opis", "opis obrazu", "opis obrazka", "opis zdjęcia", "tekst alternatywny", "alternatywa tekstowa",
        "ilustracja", "rysunek", "symbol zastępczy",
        "immagine", "fotografia", "grafica", "icona", "senza titolo", "descrizione", "descrizione dell immagine",
        "testo alternativo", "alternativa testuale", "anteprima", "illustrazione", "segnaposto",
        "imagem", "ícone", "sem título", "sem titulo", "descrição", "descricao", "descrição da imagem",
        "descricao da imagem", "alternativa textual", "figura", "ilustração", "ilustracao",
        "afbeelding", "plaatje", "beeld", "fotografie", "pictogram", "icoon", "illustratie", "zonder titel", "naamloos",
        "beschrijving", "afbeeldingsbeschrijving", "alternatieve tekst", "alt tekst", "tekstalternatief", "miniatuur",
    };

    /// <summary>Why the image is offered for a suggestion; null when its alternative looks fine or it is hidden.</summary>
    public static AltTextReason? Assess(InventoryImage image)
    {
        // Image map areas have no box of their own to take a picture of; hidden images are marked decorative already.
        if (image.Kind == "area" || image.Hidden)
        {
            return null;
        }

        var text = !string.IsNullOrWhiteSpace(image.Name) ? image.Name.Trim() : image.Alt?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return AltTextReason.Missing;
        }

        if (LooksLikeFileName(text, image.Source))
        {
            return AltTextReason.FileName;
        }

        var plain = Punctuation().Replace(text.ToLowerInvariant(), " ").Trim();
        plain = Spaces().Replace(plain, " ");
        if (plain.Length <= 1 || GenericWords.Contains(plain))
        {
            return AltTextReason.Generic;
        }

        return text.Length > TooLongLength ? AltTextReason.TooLong : null;
    }

    private static bool LooksLikeFileName(string text, string? source)
    {
        if (ImageExtension().IsMatch(text) || CameraName().IsMatch(text))
        {
            return true;
        }

        if (FileStem(source) is { Length: > 0 } stem && string.Equals(stem, text, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // One "word" joined with underscores or with a long number: hero_banner-2x, header_bg, 20240101-001.
        return !text.Contains(' ') && text.Length > 3 && (text.Contains('_') || LongNumber().IsMatch(text));
    }

    /// <summary>The file name of an image address without its extension.</summary>
    public static string? FileStem(string? source)
    {
        if (string.IsNullOrWhiteSpace(source) || source.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var path = Uri.TryCreate(source, UriKind.Absolute, out var uri) ? uri.AbsolutePath : source.Split('?', '#')[0];
        var name = Uri.UnescapeDataString(path.TrimEnd('/').Split('/')[^1]);
        var dot = name.LastIndexOf('.');
        return dot > 0 ? name[..dot] : name;
    }

    [GeneratedRegex(@"\.(jpe?g|png|gif|webp|svg|avif|bmp|tiff?|ico|heic)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ImageExtension();

    [GeneratedRegex(@"^(img|dsc|dscn|dscf|pxl|image|screenshot|screen shot|photo|bildschirmfoto|ekran görüntüsü|capture d.écran)[\s_-]*\d{2,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CameraName();

    [GeneratedRegex(@"\d{4,}")]
    private static partial Regex LongNumber();

    [GeneratedRegex(@"[\p{P}\p{S}]+")]
    private static partial Regex Punctuation();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
