using ImgSender.Core.Contacts;
using ImgSender.Core.Messaging;
using ImgSender.Core.Photos;

namespace ImgSender.Core.Tests;

public sealed class CoreTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("imgsender").FullName;
    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Theory]
    [InlineData("(801) 555-0123", "+18015550123")]
    [InlineData("1-801-555-0123", "+18015550123")]
    [InlineData("+44 20 7946 0958", "+442079460958")]
    [InlineData("555-0123", null)]
    [InlineData("801-555-0123 x5", null)]
    [InlineData("", null)]
    public void Phone_numbers(string input, string? expected)
    {
        Assert.Equal(expected is not null, PhoneNumber.TryNormalize(input, out var actual));
        Assert.Equal(expected ?? "", actual);
    }

    [Theory]
    [InlineData("1234", "leaking", "RO# 1234: leaking")]
    [InlineData("#1234", " ", "RO# 1234")]
    [InlineData(null, "leaking", "leaking")]
    [InlineData(null, null, "")]
    public void Message_text(string? ro, string? description, string expected) =>
        Assert.Equal(expected, MessageText.Compose(ro, description));

    [Fact]
    public void Coworkers_survive_reload()
    {
        var path = Path.Combine(_dir, "coworkers.json");
        var store = new CoworkerStore(path);
        var ann = new Coworker(Guid.NewGuid(), "Ann", "+18015550123");
        var bob = new Coworker(Guid.NewGuid(), "Bob", "+18015550124");
        store.Save(bob);
        store.Save(ann);
        store.Save(ann with { Name = "Anne" });
        store.RememberPicked([ann.Id, bob.Id]);
        store.Delete(bob.Id);

        var reloaded = new CoworkerStore(path);
        Assert.Equal([ann with { Name = "Anne" }], reloaded.All);
        Assert.Equal([ann.Id], reloaded.LastPicked);
    }

    [Fact]
    public async Task Photos_add_and_empty()
    {
        var store = new PhotoStore(_dir);
        var photo = await store.AddAsync(new MemoryStream([1, 2, 3]), _ => [9]);
        Assert.Equal([photo], store.All);
        Assert.Equal([1, 2, 3], File.ReadAllBytes(photo.Path));
        Assert.Equal([9], File.ReadAllBytes(photo.ThumbnailPath));

        store.Empty();
        Assert.Empty(store.All);
        Assert.Empty(Directory.GetFiles(_dir, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Pinned_photos_survive_emptying()
    {
        var store = new PhotoStore(_dir);
        var kept = await store.AddAsync(new MemoryStream([1]), _ => [9]);
        var unpinned = await store.AddAsync(new MemoryStream([2]), _ => [9]);
        store.SetPinned(kept, true);
        store.SetPinned(unpinned, true);
        store.SetPinned(unpinned, false);

        store = new PhotoStore(_dir);
        Assert.True(store.IsPinned(kept));
        Assert.False(store.IsPinned(unpinned));
        store.Empty();
        Assert.Equal([kept], store.All);
        Assert.True(File.Exists(kept.ThumbnailPath));
        Assert.True(store.IsPinned(kept));

        store.Delete(kept);
        Assert.Empty(Directory.GetFiles(_dir, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public void Zoom_keeps_the_pinched_point_in_place_and_resets()
    {
        var zoom = new PhotoZoom();
        zoom.Reset(400, 800, 3000, 3000); // Fits as 400x400, centered.
        zoom.ZoomBy(4, 300, 450);

        // The point 100 right of and 50 below center is now 4 times as far out, less the offset.
        Assert.Equal((4, -300, -150), (zoom.Scale, zoom.X, zoom.Y));
        Assert.Equal((100, 50), (100 * zoom.Scale + zoom.X, 50 * zoom.Scale + zoom.Y));

        zoom.Reset(400, 800, 3000, 3000);
        Assert.Equal((1, 0, 0), (zoom.Scale, zoom.X, zoom.Y));
    }

    [Fact]
    public void Zoom_stays_within_limits()
    {
        var zoom = new PhotoZoom();
        zoom.Reset(400, 800, 3000, 3000);
        zoom.PanBy(50, 50);
        Assert.Equal((0, 0), (zoom.X, zoom.Y));

        zoom.ZoomBy(3, 200, 400); // 1200x1200 in a 400x800 view.
        zoom.PanBy(5000, -5000);
        Assert.Equal((400, -200), (zoom.X, zoom.Y));

        zoom.ZoomBy(100, 200, 400);
        Assert.Equal(PhotoZoom.MaxScale, zoom.Scale);
        zoom.ZoomBy(0.001, 0, 0);
        Assert.Equal((1, 0, 0), (zoom.Scale, zoom.X, zoom.Y));
    }

    [Fact]
    public async Task Failed_thumbnail_leaves_nothing_behind()
    {
        var store = new PhotoStore(_dir);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.AddAsync(new MemoryStream([1]), _ => throw new InvalidOperationException()));
        Assert.Empty(store.All);
    }

    [Fact]
    public void Jpeg_fitter_takes_first_that_fits()
    {
        var result = JpegFitter.Fit(1000, (edge, quality) => new byte[edge == 1600 && quality == 75 ? 1000 : 1001]);
        Assert.Equal(1000, result.Length);
        Assert.Throws<InvalidOperationException>(() => JpegFitter.Fit(10, (_, _) => new byte[11]));
    }

    private sealed class FakeSender(string? failOn) : PerRecipientSender
    {
        public List<string> Sent { get; } = [];
        protected override Task SendOneAsync(Coworker recipient, string text, string photoPath)
        {
            var key = $"{recipient.Name}|{text}|{photoPath}";
            if (key == failOn)
                throw new InvalidOperationException("no signal");
            Sent.Add(key);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Retry_covers_only_what_did_not_send()
    {
        var ann = new Coworker(Guid.NewGuid(), "Ann", "+18015550123");
        var bob = new Coworker(Guid.NewGuid(), "Bob", "+18015550124");
        var sender = new FakeSender("Ann||p2");

        var outcome = await sender.SendAsync(new("hi", ["p1", "p2", "p3"], [ann, bob]));

        Assert.Equal(["Ann|hi|p1", "Bob|hi|p1", "Bob||p2", "Bob||p3"], sender.Sent);
        Assert.Equal("Ann: no signal", outcome.Error);
        var unsent = Assert.Single(outcome.Unsent);
        Assert.Equal("", unsent.Text);
        Assert.Equal(["p2", "p3"], unsent.PhotoPaths);
        Assert.Equal([ann], unsent.Recipients);
    }
}
