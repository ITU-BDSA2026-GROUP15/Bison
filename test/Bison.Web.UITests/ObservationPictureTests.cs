using Microsoft.Playwright;

namespace Bison.Web.UITests;

public class ObservationPictureTests : BisonPageTest
{
    [Test]
    public async Task PictureIsShownForObservationWithPicture()
    {
        await Page.GotoAsync("/");

        // We only search inside the observation that has a picture in DbInitializer,
        // so the test also catches it if the picture ends up at the wrong observation.
        var observation = Page.GetByRole(AriaRole.Listitem).Filter(new() { HasText = "About 30 spoonbills" });
        var picture = observation.GetByRole(AriaRole.Img, new() { Name = "Picture of the observed animal" });

        await Expect(picture).ToBeVisibleAsync();

        // A broken picture can still be "visible" because of the alt text.
        // naturalWidth is the image file's width and is only greater than 0 if the file was actually loaded.
        var naturalWidth = await picture.EvaluateAsync<int>("image => image.naturalWidth");

        Assert.That(naturalWidth, Is.GreaterThan(0));
    }
}
