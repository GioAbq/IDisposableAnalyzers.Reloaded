// ReSharper disable All
namespace ValidCode;

using System.Data.Entity.Infrastructure;

public class UsingConnectionFactory
{
    private readonly SqlConnectionFactory connectionFactory;

    public UsingConnectionFactory(SqlConnectionFactory connectionFactory)
    {
        this.connectionFactory = connectionFactory;
    }

    public void M()
    {
        connectionFactory.CreateConnection(string.Empty).Dispose();
        connectionFactory.CreateConnection(string.Empty)?.Dispose();
    }
}
