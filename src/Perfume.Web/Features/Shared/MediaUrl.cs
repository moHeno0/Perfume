namespace Perfume.Web.Features.Shared;

public static class MediaUrl
{
    public static string For(string fileName) => "/media/" + Uri.EscapeDataString(fileName);
}
