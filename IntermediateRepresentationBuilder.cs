using System;
using System.Collections.Generic;
using System.Globalization;

namespace TextEditor
{
    public sealed class Quadruple
    {
        public int Index { get; set; }
        public string Operation { get; set; }
        public string Arg1 { get; set; }
        public string Arg2 { get; set; }
        public string Result { get; set; }
    }

    public static class IntermediateRepresentationBuilder
    {
        public static List<Quadruple> BuildQuadruples(ExpressionNode expression)
        {
            var quadruples = new List<Quadruple>();
            int tempCounter = 0;
            BuildNode(expression, quadruples, ref tempCounter);
            return quadruples;
        }

        public static bool ContainsOnlyIntegerLiterals(ExpressionNode expression)
        {
            if (expression == null)
            {
                return false;
            }

            if (expression is NumberNode)
            {
                return true;
            }

            if (expression is IdentifierNode)
            {
                return false;
            }

            var binary = expression as BinaryExpressionNode;
            if (binary == null)
            {
                return false;
            }

            return ContainsOnlyIntegerLiterals(binary.Left) && ContainsOnlyIntegerLiterals(binary.Right);
        }

        public static List<string> BuildPoliz(ExpressionNode expression)
        {
            var result = new List<string>();
            AppendPoliz(expression, result);
            return result;
        }

        public static bool TryEvaluatePoliz(IReadOnlyList<string> polizTokens, out int value, out string errorMessage)
        {
            value = 0;
            errorMessage = string.Empty;

            if (polizTokens == null || polizTokens.Count == 0)
            {
                errorMessage = "ПОЛИЗ пуст.";
                return false;
            }

            var stack = new Stack<int>();

            foreach (string token in polizTokens)
            {
                if (int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                {
                    stack.Push(number);
                    continue;
                }

                if (stack.Count < 2)
                {
                    errorMessage = "Недостаточно операндов для вычисления ПОЛИЗ.";
                    return false;
                }

                int right = stack.Pop();
                int left = stack.Pop();

                try
                {
                    switch (token)
                    {
                        case "+":
                            stack.Push(checked(left + right));
                            break;
                        case "-":
                            stack.Push(checked(left - right));
                            break;
                        case "*":
                            stack.Push(checked(left * right));
                            break;
                        case "/":
                            if (right == 0)
                            {
                                errorMessage = "Деление на ноль в ПОЛИЗ.";
                                return false;
                            }

                            stack.Push(left / right);
                            break;
                        case "%":
                            if (right == 0)
                            {
                                errorMessage = "Остаток от деления на ноль в ПОЛИЗ.";
                                return false;
                            }

                            stack.Push(left % right);
                            break;
                        default:
                            errorMessage = "ПОЛИЗ содержит неподдерживаемый оператор.";
                            return false;
                    }
                }
                catch (OverflowException)
                {
                    errorMessage = "Переполнение при вычислении ПОЛИЗ.";
                    return false;
                }
            }

            if (stack.Count != 1)
            {
                errorMessage = "Некорректная структура ПОЛИЗ.";
                return false;
            }

            value = stack.Pop();
            return true;
        }

        private static string BuildNode(ExpressionNode expression, IList<Quadruple> quadruples, ref int tempCounter)
        {
            if (expression == null)
            {
                return "0";
            }

            if (expression is NumberNode number)
            {
                return number.Value;
            }

            if (expression is IdentifierNode identifier)
            {
                return identifier.Name;
            }

            var binary = expression as BinaryExpressionNode;
            if (binary == null)
            {
                return "0";
            }

            string left = BuildNode(binary.Left, quadruples, ref tempCounter);
            string right = BuildNode(binary.Right, quadruples, ref tempCounter);
            tempCounter++;
            string tempName = "t" + tempCounter;

            quadruples.Add(new Quadruple
            {
                Index = quadruples.Count + 1,
                Operation = binary.Operation,
                Arg1 = left,
                Arg2 = right,
                Result = tempName
            });

            return tempName;
        }

        private static void AppendPoliz(ExpressionNode expression, IList<string> output)
        {
            if (expression == null)
            {
                return;
            }

            if (expression is NumberNode number)
            {
                output.Add(number.Value);
                return;
            }

            if (expression is IdentifierNode identifier)
            {
                output.Add(identifier.Name);
                return;
            }

            var binary = expression as BinaryExpressionNode;
            if (binary == null)
            {
                return;
            }

            AppendPoliz(binary.Left, output);
            AppendPoliz(binary.Right, output);
            output.Add(binary.Operation);
        }
    }
}
