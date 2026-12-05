using System;
using System.Collections.Generic;

namespace ArgonCalculator.Models;

public static class ArgonCalculatorEngine
{
    public static void Calculate(Stack<decimal> values, Stack<char> operators)
    {
        if (values.Count < 2)
            throw new InvalidOperationException("Недостаточно чисел для выполнения операции.");

        if (operators.Count == 0)
            throw new InvalidOperationException("Не указан математический оператор.");

        decimal right = values.Pop();
        decimal left = values.Pop();
        char operation = operators.Pop();

        decimal result = operation switch
        {
            '+' => left + right,
            '-' => left - right,
            '*' => left * right,
            '/' => right == 0m
                ? throw new DivideByZeroException()
                : left / right,
            '%' => left / 100m * right,
            _ => throw new InvalidOperationException("Неизвестный математический оператор.")
        };

        values.Push(result);
    }
}
