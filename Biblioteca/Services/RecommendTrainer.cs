using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Trainers;

namespace Biblioteca.Services;

public class RecommenderTrainer(LibraryContext db, IWebHostEnvironment env)
{
    public async Task<(double Rmse, int Count)> TrainAsync()
    {
        // 1. evaluările din baza de date -> BookRating
        var ratings = await db.Rating.AsNoTracking()
            .Select(r => new BookRating
            {
                UserId = r.ReaderId,
                BookId = r.BookID,
                Rating = r.Stars
            })
            .ToListAsync();

        if (ratings.Count < 10)
            throw new InvalidOperationException("Prea puține evaluări pentru antrenare. Importați mai întâi CSV-ul.");

        // 2. date + split + pipeline (la fel ca în Î4)
        var ml = new MLContext(seed: 1);
        IDataView data = ml.Data.LoadFromEnumerable(ratings);
        var split = ml.Data.TrainTestSplit(data, testFraction: 0.2);

        var options = new MatrixFactorizationTrainer.Options
        {
            MatrixColumnIndexColumnName = "UserKey",
            MatrixRowIndexColumnName = "BookKey",
            LabelColumnName = "Label",
            NumberOfIterations = 20,
            ApproximationRank = 16
        };

        var pipeline = ml.Transforms.Conversion.MapValueToKey("UserKey", "UserId")
            .Append(ml.Transforms.Conversion.MapValueToKey("BookKey", "BookId"))
            .Append(ml.Recommendation().Trainers.MatrixFactorization(options));

        ITransformer model = pipeline.Fit(split.TrainSet);

        // 3. evaluare pe setul de test + salvare
        var metrics = ml.Regression.Evaluate(model.Transform(split.TestSet));

        var path = Path.Combine(env.ContentRootPath, "MLModels", "BookRecommender.zip");
        var tmp = path + ".tmp";
        ml.Model.Save(model, data.Schema, tmp);
        File.Move(tmp, path, overwrite: true);

        return (metrics.RootMeanSquaredError, ratings.Count);
    }
}