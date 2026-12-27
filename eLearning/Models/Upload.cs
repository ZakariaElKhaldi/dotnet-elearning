namespace eLearning.Models;

public class Upload
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required byte[] Bytes { get; set; }
    public required string ContentType { get; set; }
}
