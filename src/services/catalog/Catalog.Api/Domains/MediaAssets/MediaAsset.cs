namespace Catalog.Api.Domains.MediaAssets;

/// <summary>Medya tipi (031 — nop Picture/Video/Download birleşimi, lab portu).</summary>
public enum MediaType { Picture, Video, Download }

/// <summary>Medya varlığı (031 — lab portu). Fiziki bit bu modelde DEĞİL; yalnız metadata + URL
/// (File BC bilgeliği — byte orada, kayıt burada). Tüketicisi sonraki dilim (ürün medya galerisi).</summary>
public class MediaAsset : AggregateRoot
{
    public MediaType Type { get; private set; }
    public string ContentType { get; private set; } = default!;
    public string FileName { get; private set; } = default!;
    public string Url { get; private set; } = default!;

    private MediaAsset() { }

    /// <summary>Medya kaydı oluşturur. Dosya adı veya içerik tipi boş → Error.</summary>
    public static ResultDomain<MediaAsset> Create(MediaType type, string contentType, string fileName, string url)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return ResultDomain<MediaAsset>.Error(new MessageItem
            { Property = nameof(FileName), Code = CatalogResourceConstants.MEDIA_FILE_NAME_REQUIRED });
        if (string.IsNullOrWhiteSpace(contentType))
            return ResultDomain<MediaAsset>.Error(new MessageItem
            { Property = nameof(ContentType), Code = CatalogResourceConstants.MEDIA_CONTENT_TYPE_REQUIRED });
        return ResultDomain<MediaAsset>.Ok(new MediaAsset
        {
            Type = type, ContentType = contentType.Trim(), FileName = fileName.Trim(), Url = url
        });
    }
}
