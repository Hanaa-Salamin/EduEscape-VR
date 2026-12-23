using EduEscape.Api.Interfaces;
namespace EduEscape.Api.Services;

/// <summary>
/// Design Pattern 2 (Strategy) - بديل جاهز: النجاح عند الوصول لحد أدنى (مثلاً 4/5).
/// غير مفعّل افتراضياً لأن BR-12 تتطلب 5/5. يُفعَّل فقط بإضافة Quiz:MinPassScore في الإعدادات.
/// </summary>
public class ThresholdPassPolicy : IPassPolicy
{
    private readonly int _minScore;

    public ThresholdPassPolicy(int minScore)
    {
        if (minScore < 1) throw new ArgumentOutOfRangeException(nameof(minScore), "Minimum score must be at least 1.");
        _minScore = minScore;
    }

    public bool IsPassed(int score, int totalQuestions) => totalQuestions > 0 && score >= _minScore;
}
