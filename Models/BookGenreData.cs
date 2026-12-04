using Microsoft.ML.Data;

namespace Biblioteca.Models;

public class BookGenreInput
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Genre { get; set; } = string.Empty;
}

public class BookGenrePrediction
{
    [ColumnName("PredictedLabel")]
    public string PredictedGenre { get; set; } = string.Empty;

    public float[] Score { get; set; } = [];
}