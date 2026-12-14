namespace EduSubmit.Grading;

public static class GradingRules
{
    public static int Score(string answerText)
    {
        var length = answerText.Trim().Length;
        return length switch
        {
            >= 80 => 10,
            >= 40 => 8,
            >= 12 => 6,
            _ => 3
        };
    }

    public static string Feedback(int score) => score >= 8
        ? "Bai nop co cau tra loi ro rang, du thong tin chinh."
        : "Bai nop can bo sung lap luan va vi du cu the hon.";
}
