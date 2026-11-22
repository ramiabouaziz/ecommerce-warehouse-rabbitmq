using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;
using OnlineStore.Web.TagHelpers;

namespace OnlineStore.Tests;

public sealed class ProductPhotoTests
{
    [Theory]
    [InlineData("/assets/products/halo-wireless-headphones.svg", "/assets/products/halo-wireless-headphones.webp")]
    [InlineData("/assets/products/halo-wireless-headphones.webp", "/assets/products/halo-wireless-headphones.webp")]
    [InlineData("/assets/products/fallback.svg", "/assets/products/fallback.svg")]
    [InlineData("https://example.com/product.svg", "https://example.com/product.svg")]
    [InlineData("/assets/products/../private.svg", "/assets/products/../private.svg")]
    public void Legacy_order_image_resolves_only_when_a_local_product_photo_exists(string storedPath, string displayedPath)
    {
        var attributes = new TagHelperAttributeList { { "src", storedPath }, { "nova-product-photo", "" } };
        var context = new TagHelperContext(attributes, new Dictionary<object, object>(), "photo");
        var output = new TagHelperOutput("img", new TagHelperAttributeList(attributes), (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        new ProductPhotoTagHelper(new EnvironmentStub()).Process(context, output);
        Assert.Equal(displayedPath, output.Attributes["src"].Value);
        Assert.DoesNotContain(output.Attributes, attribute => attribute.Name == "nova-product-photo");
        // The input model/snapshot is a string and is never written back to the database.
        Assert.Equal(storedPath, context.AllAttributes["src"].Value);
    }

    private sealed class EnvironmentStub : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "PhotoTests";
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = "";
        public string WebRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new PhotoFiles();
    }
    private sealed class PhotoFiles : IFileProvider
    {
        public IFileInfo GetFileInfo(string path) => path == "assets/products/halo-wireless-headphones.webp" ? new PhotoFile() : new NotFoundFileInfo(path);
        public IDirectoryContents GetDirectoryContents(string subpath) => NotFoundDirectoryContents.Singleton;
        public IChangeToken Watch(string filter) => NullChangeToken.Singleton;
    }
    private sealed class PhotoFile : IFileInfo
    {
        public bool Exists => true;
        public long Length => 1;
        public string? PhysicalPath => null;
        public string Name => "halo-wireless-headphones.webp";
        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;
        public bool IsDirectory => false;
        public Stream CreateReadStream() => new MemoryStream([0]);
    }
}
