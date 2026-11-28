using Catalog.Api.Domains.MediaAssets;

namespace Catalog.Api.Tests;

// 031: MediaAsset aggregate (lab portu) — yalnız metadata+URL; fiziki bit File BC'de.
public class MediaAssetTests
{
    [Fact]
    public void Create_EmptyFileName_ReturnsError() =>
        MediaAsset.Create(MediaType.Picture, "image/jpeg", "  ", "http://x/y.jpg").IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_EmptyContentType_ReturnsError() =>
        MediaAsset.Create(MediaType.Picture, "  ", "y.jpg", "http://x/y.jpg").IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_Valid_SetsFields()
    {
        var m = MediaAsset.Create(MediaType.Video, "video/mp4", "clip.mp4", "http://x/clip.mp4").Data!;
        m.Type.ShouldBe(MediaType.Video);
        m.ContentType.ShouldBe("video/mp4");
        m.FileName.ShouldBe("clip.mp4");
        m.Url.ShouldBe("http://x/clip.mp4");
    }
}
