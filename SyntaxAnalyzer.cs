using System;
using System.Collections.Generic;
using System.Linq;

namespace TextEditor
{
    public sealed class SyntaxAnalyzer
    {
        private List<LexemeEntry> _tokens;
        private int _position;
        private List<SyntaxError> _errors;

        public sealed class SyntaxAnalysisResult
        {
            public bool IsSuccess { get; set; }
            public List<SyntaxError> Errors { get; set; }
            public ExpressionRootNode AstRoot { get; set; }

            public SyntaxAnalysisResult()
            {
                IsSuccess = true;
                Errors = new List<SyntaxError>();
            }
        }

        public SyntaxAnalysisResult Analyze(LexicalAnalysisResult lexicalResult)
        {
            var result = new SyntaxAnalysisResult();

            if (lexicalResult == null || lexicalResult.Entries == null)
            {
                result.IsSuccess = false;
                result.Errors.Add(new SyntaxError(string.Empty, 1, 1, "Пустой входной поток."));
                return result;
            }

            _tokens = lexicalResult.Entries
                .Where(entry => entry.Kind != LexemeKind.Whitespace)
                .ToList();

            _position = 0;
            _errors = new List<SyntaxError>();

            if (_tokens.Count == 0)
            {
                result.IsSuccess = false;
                result.Errors.Add(new SyntaxError(string.Empty, 1, 1, "Пустой входной поток."));
                return result;
            }

            ExpressionNode expression = ParseE();

            while (!IsAtEnd())
            {
                LexemeEntry extra = Current();
                if (extra == null)
                {
                    break;
                }

                if (extra.Kind == LexemeKind.RightParen)
                {
                    AddError(extra, "Лишняя закрывающая скобка.");
                }
                else if (extra.Kind == LexemeKind.Number ||
                         extra.Kind == LexemeKind.Identifier ||
                         extra.Kind == LexemeKind.LeftParen)
                {
                    AddError(extra, "Пропущен оператор между операндами.");
                }
                else if (extra.Kind == LexemeKind.Error)
                {
                    AddError(extra, "Неверный символ в выражении.");
                }
                else
                {
                    AddError(extra, "Лишний символ в конце выражения.");
                }

                Advance();
            }

            result.Errors = _errors;
            result.IsSuccess = _errors.Count == 0;

            if (result.IsSuccess && expression != null)
            {
                result.AstRoot = new ExpressionRootNode(expression, expression.Line, expression.Column);
            }

            return result;
        }

        // E -> T A
        // A -> epsilon | + T A | - T A
        private ExpressionNode ParseE()
        {
            ExpressionNode left = ParseT();

            while (Match(LexemeKind.Plus) || Match(LexemeKind.Minus))
            {
                LexemeEntry op = Previous();
                ExpressionNode right = ParseT();
                left = new BinaryExpressionNode(op.Value, left, right, op.Line, op.StartColumn);
            }

            return left;
        }

        // T -> F B
        // B -> epsilon | * F B | / F B | % F B
        private ExpressionNode ParseT()
        {
            ExpressionNode left = ParseF();

            while (Match(LexemeKind.Multiply) || Match(LexemeKind.Divide) || Match(LexemeKind.Modulo))
            {
                LexemeEntry op = Previous();
                ExpressionNode right = ParseF();
                left = new BinaryExpressionNode(op.Value, left, right, op.Line, op.StartColumn);
            }

            return left;
        }

        // F -> num | id | (E)
        private ExpressionNode ParseF()
        {
            if (Match(LexemeKind.Number))
            {
                LexemeEntry token = Previous();
                return new NumberNode(token.Value, token.Line, token.StartColumn);
            }

            if (Match(LexemeKind.Identifier))
            {
                LexemeEntry token = Previous();
                return new IdentifierNode(token.Value, token.Line, token.StartColumn);
            }

            if (Match(LexemeKind.LeftParen))
            {
                LexemeEntry openParen = Previous();
                ExpressionNode expression = ParseE();

                if (!Match(LexemeKind.RightParen))
                {
                    LexemeEntry token = Current();
                    if (token == null)
                    {
                        AddError(openParen.Line, openParen.EndColumn + 1, string.Empty, "Пропущена закрывающая скобка.");
                    }
                    else
                    {
                        AddError(token, "Пропущена закрывающая скобка перед этим фрагментом.");
                    }
                }

                return expression;
            }

            LexemeEntry current = Current();
            if (current == null)
            {
                LexemeEntry previous = Previous();
                int line = previous != null ? previous.Line : 1;
                int column = previous != null ? previous.EndColumn + 1 : 1;
                AddError(line, column, string.Empty, "Пропущен операнд в конце выражения.");
                return CreateSyntheticOperand(line, column);
            }

            if (current.Kind == LexemeKind.RightParen)
            {
                AddError(current, "Лишняя закрывающая скобка.");
                return CreateSyntheticOperand(current.Line, current.StartColumn);
            }

            if (current.Kind == LexemeKind.Plus ||
                current.Kind == LexemeKind.Minus ||
                current.Kind == LexemeKind.Multiply ||
                current.Kind == LexemeKind.Divide ||
                current.Kind == LexemeKind.Modulo)
            {
                AddError(current, "Пропущен операнд.");
                return CreateSyntheticOperand(current.Line, current.StartColumn);
            }

            if (current.Kind == LexemeKind.Error)
            {
                AddError(current, "Неверный символ в выражении.");
                Advance();
                return CreateSyntheticOperand(current.Line, current.StartColumn);
            }

            AddError(current, "Ожидался операнд или открывающая скобка.");
            Advance();
            return CreateSyntheticOperand(current.Line, current.StartColumn);
        }

        private NumberNode CreateSyntheticOperand(int line, int column)
        {
            return new NumberNode("0", line, column);
        }

        private bool Match(LexemeKind kind)
        {
            if (Check(kind))
            {
                Advance();
                return true;
            }

            return false;
        }

        private bool Check(LexemeKind kind)
        {
            if (IsAtEnd())
            {
                return false;
            }

            return Current().Kind == kind;
        }

        private LexemeEntry Advance()
        {
            if (!IsAtEnd())
            {
                _position++;
            }

            return Previous();
        }

        private bool IsAtEnd()
        {
            return _position >= _tokens.Count;
        }

        private LexemeEntry Current()
        {
            if (IsAtEnd())
            {
                return null;
            }

            return _tokens[_position];
        }

        private LexemeEntry Previous()
        {
            if (_position <= 0 || _position - 1 >= _tokens.Count)
            {
                return null;
            }

            return _tokens[_position - 1];
        }

        private void AddError(LexemeEntry token, string description)
        {
            if (token == null)
            {
                AddError(1, 1, string.Empty, description);
                return;
            }

            AddError(token.Line, token.StartColumn, token.Value, description);
        }

        private void AddError(int line, int column, string fragment, string description)
        {
            _errors.Add(new SyntaxError(fragment ?? string.Empty, line, column, description));
        }
    }
}
