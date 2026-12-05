namespace ArgonCalculator.Models;

public static class CheckingOperators
{
    public static bool IsOperator(string? token) =>
        token is { Length: 1 } &&
        (token[0] == '+' || token[0] == '-' || token[0] == '*' || token[0] == '/' || token[0] == '%');
}
