namespace TP1.Models;

public class MovieListItemVm
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string GenreName { get; init; } = string.Empty;
    public bool IsAvailable { get; init; }
}
