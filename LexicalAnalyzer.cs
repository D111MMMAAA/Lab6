using System;
using System.Collections.Generic;

namespace TextEditor
{
    public enum LexemeKind
    {
        Identifier,
        Number,
        Plus,
        Minus,
        Multiply,
        Divide,
        Modulo,
        LeftParen,
        RightParen,
        Whitespace,
        Error
    }

    public sealed class LexemeEntry
    {
        public int Code { get; set; }
        public LexemeKind Kind { get; set; }
        public string Value { get; set; }
        public int Line { get; set; }
        public int StartColumn { get; set; }
        public int EndColumn { get; set; }
        public string ErrorMessage { get; set; }

        public bool IsError
        {
            get { return Kind == LexemeKind.Error; }
        }
    }

    public sealed class LexicalAnalysisResult
    {
        public List<LexemeEntry> Entries { get; set; }

        public LexicalAnalysisResult()
        {
            Entries = new List<LexemeEntry>();
        }
    }

    public sealed class LexicalAnalyzer
    {
        private const int IdentifierCode = 1;
        private const int NumberCode = 2;
        private const int PlusCode = 3;
        private const int MinusCode = 4;
        private const int MultiplyCode = 5;
        private const int DivideCode = 6;
        private const int ModuloCode = 7;
        private const int LeftParenCode = 8;
        private const int RightParenCode = 9;
        private const int WhitespaceCode = 10;
        private const int ErrorCode = 99;

        public LexicalAnalysisResult Analyze(string text)
        {
            var result = new LexicalAnalysisResult();
            if (text == null)
            {
                return result;
            }

            int index = 0;
            int line = 1;
            int column = 1;

            while (index < text.Length)
            {
                char current = text[index];

                if (current == '\r')
                {
                    index++;
                    if (index < text.Length && text[index] == '\n')
                    {
                        index++;
                    }

                    line++;
                    column = 1;
                    continue;
                }

                if (current == '\n')
                {
                    index++;
                    line++;
                    column = 1;
                    continue;
                }

                if (current == ' ' || current == '\t')
                {
                    result.Entries.Add(new LexemeEntry
                    {
                        Code = WhitespaceCode,
                        Kind = LexemeKind.Whitespace,
                        Value = current.ToString(),
                        Line = line,
                        StartColumn = column,
                        EndColumn = column
                    });

                    index++;
                    column++;
                    continue;
                }

                if (char.IsLetter(current))
                {
                    int startIndex = index;
                    int startColumn = column;

                    while (index < text.Length)
                    {
                        char symbol = text[index];
                        if (!(char.IsLetterOrDigit(symbol) || symbol == '_'))
                        {
                            break;
                        }

                        index++;
                        column++;
                    }

                    string value = text.Substring(startIndex, index - startIndex);
                    result.Entries.Add(new LexemeEntry
                    {
                        Code = IdentifierCode,
                        Kind = LexemeKind.Identifier,
                        Value = value,
                        Line = line,
                        StartColumn = startColumn,
                        EndColumn = column - 1
                    });

                    continue;
                }

                if (char.IsDigit(current))
                {
                    int startIndex = index;
                    int startColumn = column;

                    while (index < text.Length && char.IsDigit(text[index]))
                    {
                        index++;
                        column++;
                    }

                    string value = text.Substring(startIndex, index - startIndex);
                    result.Entries.Add(new LexemeEntry
                    {
                        Code = NumberCode,
                        Kind = LexemeKind.Number,
                        Value = value,
                        Line = line,
                        StartColumn = startColumn,
                        EndColumn = column - 1
                    });

                    continue;
                }

                if (TryReadSingleCharLexeme(current, line, column, out var lexeme))
                {
                    result.Entries.Add(lexeme);
                    index++;
                    column++;
                    continue;
                }

                string errorMessage = current == '_'
                    ? "identifier_must_start_with_letter"
                    : "invalid_symbol";

                result.Entries.Add(new LexemeEntry
                {
                    Code = ErrorCode,
                    Kind = LexemeKind.Error,
                    Value = current.ToString(),
                    Line = line,
                    StartColumn = column,
                    EndColumn = column,
                    ErrorMessage = errorMessage
                });

                index++;
                column++;
            }

            return result;
        }

        private static bool TryReadSingleCharLexeme(char value, int line, int column, out LexemeEntry entry)
        {
            entry = null;

            switch (value)
            {
                case '+':
                    entry = CreateEntry(PlusCode, LexemeKind.Plus, value, line, column);
                    return true;
                case '-':
                    entry = CreateEntry(MinusCode, LexemeKind.Minus, value, line, column);
                    return true;
                case '*':
                    entry = CreateEntry(MultiplyCode, LexemeKind.Multiply, value, line, column);
                    return true;
                case '/':
                    entry = CreateEntry(DivideCode, LexemeKind.Divide, value, line, column);
                    return true;
                case '%':
                    entry = CreateEntry(ModuloCode, LexemeKind.Modulo, value, line, column);
                    return true;
                case '(':
                    entry = CreateEntry(LeftParenCode, LexemeKind.LeftParen, value, line, column);
                    return true;
                case ')':
                    entry = CreateEntry(RightParenCode, LexemeKind.RightParen, value, line, column);
                    return true;
                default:
                    return false;
            }
        }

        private static LexemeEntry CreateEntry(int code, LexemeKind kind, char value, int line, int column)
        {
            return new LexemeEntry
            {
                Code = code,
                Kind = kind,
                Value = value.ToString(),
                Line = line,
                StartColumn = column,
                EndColumn = column
            };
        }
    }
}
