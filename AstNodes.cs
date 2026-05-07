using System;
using System.Collections.Generic;

namespace TextEditor
{
    public abstract class AstNode
    {
        protected AstNode(int line, int column)
        {
            Line = line;
            Column = column;
        }

        public int Line { get; private set; }
        public int Column { get; private set; }
        public abstract string NodeType { get; }

        public virtual IReadOnlyList<AstNode> Children
        {
            get { return Array.Empty<AstNode>(); }
        }

        public abstract string GetDisplayText();
    }

    public sealed class ExpressionRootNode : AstNode
    {
        private readonly ExpressionNode _expression;

        public ExpressionRootNode(ExpressionNode expression, int line, int column)
            : base(line, column)
        {
            _expression = expression;
        }

        public override string NodeType
        {
            get { return "ExpressionRootNode"; }
        }

        public ExpressionNode Expression
        {
            get { return _expression; }
        }

        public override IReadOnlyList<AstNode> Children
        {
            get
            {
                if (_expression == null)
                {
                    return Array.Empty<AstNode>();
                }

                return new AstNode[] { _expression };
            }
        }

        public override string GetDisplayText()
        {
            return "ExpressionRootNode";
        }
    }

    public abstract class ExpressionNode : AstNode
    {
        protected ExpressionNode(int line, int column)
            : base(line, column)
        {
        }
    }

    public sealed class NumberNode : ExpressionNode
    {
        public NumberNode(string value, int line, int column)
            : base(line, column)
        {
            Value = value ?? string.Empty;
        }

        public string Value { get; private set; }

        public override string NodeType
        {
            get { return "NumberNode"; }
        }

        public override string GetDisplayText()
        {
            return string.Format("NumberNode ({0})", Value);
        }
    }

    public sealed class IdentifierNode : ExpressionNode
    {
        public IdentifierNode(string name, int line, int column)
            : base(line, column)
        {
            Name = name ?? string.Empty;
        }

        public string Name { get; private set; }

        public override string NodeType
        {
            get { return "IdentifierNode"; }
        }

        public override string GetDisplayText()
        {
            return string.Format("IdentifierNode ({0})", Name);
        }
    }

    public sealed class BinaryExpressionNode : ExpressionNode
    {
        private readonly ExpressionNode _left;
        private readonly ExpressionNode _right;

        public BinaryExpressionNode(string operation, ExpressionNode left, ExpressionNode right, int line, int column)
            : base(line, column)
        {
            Operation = operation ?? string.Empty;
            _left = left;
            _right = right;
        }

        public string Operation { get; private set; }

        public ExpressionNode Left
        {
            get { return _left; }
        }

        public ExpressionNode Right
        {
            get { return _right; }
        }

        public override string NodeType
        {
            get { return "BinaryExpressionNode"; }
        }

        public override IReadOnlyList<AstNode> Children
        {
            get
            {
                var children = new List<AstNode>(2);
                if (_left != null)
                {
                    children.Add(_left);
                }

                if (_right != null)
                {
                    children.Add(_right);
                }

                return children;
            }
        }

        public override string GetDisplayText()
        {
            return string.Format("BinaryExpressionNode ({0})", Operation);
        }
    }
}
