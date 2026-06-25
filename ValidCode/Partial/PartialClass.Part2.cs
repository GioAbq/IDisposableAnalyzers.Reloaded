namespace ValidCode.Partial;

public partial class PartialClass
{
    protected virtual void Dispose(bool disposing)
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        if (disposing)
        {
            disposable.Dispose();
        }
    }
}
