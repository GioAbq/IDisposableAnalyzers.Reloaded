namespace ValidCode.Inheritance;

using System.IO;

public class AbstractFooImpl1 : AbstractFooBase
{
    private readonly Stream stream = File.OpenRead(string.Empty);
    private bool disposed;

    protected override void Dispose(bool disposing)
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        if (disposing)
        {
            stream.Dispose();
        }

        base.Dispose(disposing);
    }
}
