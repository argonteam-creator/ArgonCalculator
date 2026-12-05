namespace ArgonCalculator.Models;

public static class Prioritizer
{
    public static int GetPriority(char operation) => operation switch
    {
        '+' or '-' => 1,
        '*' or '/' or '%' => 2,
        _ => 0
    };
}
