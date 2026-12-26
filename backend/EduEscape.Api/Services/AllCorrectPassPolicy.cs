using EduEscape.Api.Interfaces;
namespace EduEscape.Api.Services;

/// <summary>BR-12: النجاح فقط عند 5/5 (كل الإجابات صحيحة).</summary>
// Design Pattern 2: Strategy (Behavioral) - ConcreteStrategy رقم 1 (الافتراضية).
public class AllCorrectPassPolicy : IPassPolicy
{
    public bool IsPassed(int score, int totalQuestions) => totalQuestions > 0 && score == totalQuestions;
}
