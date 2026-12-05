using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using ArgonCalculator.Models;

namespace ArgonCalculator.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private string _calculations = "0";
    private bool _isShowingError;
    private bool _isResultDisplayed;

    public string Calculations
    {
        get => _calculations;
        private set
        {
            if (_calculations == value)
                return;

            _calculations = value;
            OnPropertyChanged();
        }
    }

    public ICommand NumberCommand { get; }
    public ICommand ChangeSymbolCommand { get; }
    public ICommand ClearAllCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand AdditionCommand { get; }
    public ICommand SubtractionCommand { get; }
    public ICommand MultiplicationCommand { get; }
    public ICommand DivisionCommand { get; }
    public ICommand SearchPercentCommand { get; }
    public ICommand SquareCommand { get; }
    public ICommand EqualsCommand { get; }
    public ICommand SaveMemoryCommand { get; }
    public ICommand ReadMemoryCommand { get; }
    public ICommand ClearMemoryCommand { get; }

    public MainWindowViewModel()
    {
        NumberCommand = new RelayCommand(AddNumber);
        ChangeSymbolCommand = new RelayCommand(ChangeSymbol);
        ClearAllCommand = new RelayCommand(_ => ClearAll());
        ClearCommand = new RelayCommand(_ => ClearLast());
        AdditionCommand = new RelayCommand(_ => AppendOperator('+'));
        SubtractionCommand = new RelayCommand(_ => AppendOperator('-'));
        MultiplicationCommand = new RelayCommand(_ => AppendOperator('*'));
        DivisionCommand = new RelayCommand(_ => AppendOperator('/'));
        SearchPercentCommand = new RelayCommand(_ => AppendOperator('%'));
        SquareCommand = new RelayCommand(_ => SquareCurrentOperand());
        EqualsCommand = new RelayCommand(_ => CalculateResult());
        SaveMemoryCommand = new RelayCommand(_ => SaveMemory());
        ReadMemoryCommand = new RelayCommand(_ => ReadMemory());
        ClearMemoryCommand = new RelayCommand(_ => Memory.PartMemory = string.Empty);
    }

    private void AddNumber(object? parameter)
    {
        string number = parameter?.ToString() ?? string.Empty;
        if (number.Length == 0 || number.Any(c => !char.IsAsciiDigit(c) && c != '.'))
            return;

        // A digit typed after '=' starts a new calculation; operators continue from the result.
        PrepareForNewInput(startNewCalculation: true);

        var (prefix, currentOperand) = SplitCurrentOperand(Calculations);

        if (number == ".")
        {
            if (currentOperand.Contains('.'))
                return;

            if (currentOperand.Length == 0 || currentOperand == "-")
                Calculations += "0";

            Calculations += number;
            return;
        }

        // Replace a leading zero in the active operand, not only when the whole
        // expression consists of zero (for example, "12 + 0" -> "12 + 5").
        if (currentOperand == "0" || currentOperand == "-0")
        {
            string sign = currentOperand.StartsWith("-", StringComparison.Ordinal) ? "-" : string.Empty;
            string replacement = number == "00" ? "0" : number;
            Calculations = prefix + sign + replacement;
            return;
        }

        // Two zeroes at the beginning of an empty operand represent a single zero.
        if (currentOperand.Length == 0 && number == "00")
        {
            Calculations += "0";
            return;
        }

        Calculations += number;
    }

    private void ChangeSymbol(object? parameter)
    {
        PrepareForNewInput();
        if (string.IsNullOrWhiteSpace(Calculations))
            return;

        var (prefix, operand) = SplitCurrentOperand(Calculations);
        if (operand.Length == 0)
        {
            Calculations += "-";
            return;
        }

        Calculations = operand.StartsWith("-", StringComparison.Ordinal)
            ? prefix + operand[1..]
            : prefix + "-" + operand;
    }

    private void ClearAll()
    {
        _isShowingError = false;
        _isResultDisplayed = false;
        Calculations = "0";
    }

    private void ClearLast()
    {
        if (_isShowingError)
        {
            ClearAll();
            return;
        }

        _isResultDisplayed = false;

        if (Calculations.Length <= 1 ||
            (Calculations.Length == 2 && Calculations.StartsWith("-", StringComparison.Ordinal)))
        {
            Calculations = "0";
            return;
        }

        Calculations = Calculations[..^1];
        if (Calculations.Length == 0 || Calculations == "-")
            Calculations = "0";
    }

    private void AppendOperator(char operation)
    {
        PrepareForNewInput();
        string text = Calculations.TrimEnd();
        if (text.Length == 0)
            text = "0";

        // Replace a trailing binary operator. If the user has entered a unary minus
        // after a binary operator (for example, "8 + -"), replace both tokens.
        string[] tokens = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length > 0 && CheckingOperators.IsOperator(tokens[^1]))
        {
            int tokensToRemove = tokens.Length > 1 && CheckingOperators.IsOperator(tokens[^2]) ? 2 : 1;
            text = string.Join(" ", tokens.Take(tokens.Length - tokensToRemove));
            if (text.Length == 0)
                text = "0";
        }

        Calculations = $"{text} {operation} ";
        _isResultDisplayed = false;
    }

    private void SquareCurrentOperand()
    {
        bool wasResultDisplayed = _isResultDisplayed;
        PrepareForNewInput();

        var (prefix, operand) = SplitCurrentOperand(Calculations);
        if (!TryParseNumber(operand, out decimal value))
        {
            ShowError("Введите число для возведения в квадрат.");
            return;
        }

        try
        {
            Calculations = prefix + (value * value).ToString(CultureInfo.InvariantCulture);
            _isResultDisplayed = wasResultDisplayed;
        }
        catch (OverflowException)
        {
            ShowError("Результат слишком большой.");
        }
    }

    private void CalculateResult()
    {
        if (_isShowingError)
            return;

        string[] tokens = Calculations.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
            return;

        var values = new Stack<decimal>();
        var operators = new Stack<char>();
        bool expectingNumber = true;

        try
        {
            foreach (string token in tokens)
            {
                if (expectingNumber)
                {
                    if (!TryParseNumber(token, out decimal number))
                        throw new FormatException("Проверьте порядок чисел и операторов.");

                    values.Push(number);
                    expectingNumber = false;
                    continue;
                }

                if (!CheckingOperators.IsOperator(token))
                    throw new FormatException("Проверьте порядок чисел и операторов.");

                char operation = token[0];
                while (operators.Count > 0 &&
                       Prioritizer.GetPriority(operators.Peek()) >= Prioritizer.GetPriority(operation))
                {
                    ArgonCalculatorEngine.Calculate(values, operators);
                }

                operators.Push(operation);
                expectingNumber = true;
            }

            if (expectingNumber)
                throw new FormatException("После оператора необходимо ввести число.");

            while (operators.Count > 0)
                ArgonCalculatorEngine.Calculate(values, operators);

            if (values.Count != 1)
                throw new FormatException("Не удалось разобрать выражение.");

            Calculations = values.Pop().ToString(CultureInfo.InvariantCulture);
            _isResultDisplayed = true;
        }
        catch (DivideByZeroException)
        {
            ShowError("Деление на ноль невозможно.");
        }
        catch (OverflowException)
        {
            ShowError("Результат слишком большой.");
        }
        catch (FormatException exception)
        {
            ShowError(exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            ShowError(exception.Message);
        }
    }

    private void SaveMemory()
    {
        if (!_isShowingError && !string.IsNullOrWhiteSpace(Calculations))
            Memory.PartMemory = Calculations;
    }

    private void ReadMemory()
    {
        if (string.IsNullOrWhiteSpace(Memory.PartMemory))
            return;

        _isShowingError = false;
        _isResultDisplayed = false;
        Calculations = Memory.PartMemory;
    }

    private static bool TryParseNumber(string value, out decimal number) =>
        decimal.TryParse(
            value,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out number);

    private static (string Prefix, string Operand) SplitCurrentOperand(string value)
    {
        int lastIndex = -1;
        int delimiterLength = 0;

        foreach (char operation in new[] { '+', '-', '*', '/', '%' })
        {
            string delimiter = $" {operation} ";
            int index = value.LastIndexOf(delimiter, StringComparison.Ordinal);
            if (index > lastIndex)
            {
                lastIndex = index;
                delimiterLength = delimiter.Length;
            }
        }

        if (lastIndex < 0)
            return (string.Empty, value);

        int prefixLength = lastIndex + delimiterLength;
        return (value[..prefixLength], value[prefixLength..]);
    }

    private void PrepareForNewInput(bool startNewCalculation = false)
    {
        if (_isShowingError)
        {
            _isShowingError = false;
            _isResultDisplayed = false;
            Calculations = "0";
            return;
        }

        if (startNewCalculation && _isResultDisplayed)
        {
            _isResultDisplayed = false;
            Calculations = "0";
        }
    }

    private void ShowError(string message)
    {
        _isShowingError = true;
        _isResultDisplayed = false;
        Calculations = message;
    }
}
