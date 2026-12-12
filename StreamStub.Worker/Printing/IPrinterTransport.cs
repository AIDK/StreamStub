namespace StreamStub.Worker.Printing;

public interface IPrinterTransport
{
    Task WriteAsync(byte[] data, CancellationToken ct);
}
