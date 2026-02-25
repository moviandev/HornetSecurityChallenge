namespace Hornet.Domain.Entities;

public class HashRecord
{
    public long Id { get; set; }

    public DateTime Date { get; set; }

    public string Sha1 { get; set; } = default!;
}
