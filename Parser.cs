using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace asmpp
{
	internal class Parser
	{
		public static ParseTreeBranch Parse(List<Token> tokens)
		{
			ParseTreeBranch program = new(BranchType.Program);

			int i = 0;
			List<ParseTreeBranch> currentBranch = [program];
			while (i < tokens.Count)
			{
				Token token = tokens[i];

				if (token.type == TokenType.Section)
				{
					i++;
					if (tokens[i].type != TokenType.SectionLabel)
					{
						Program.Errors.Add(new($"expected section label but got {tokens[i].value}", ErrorSeverity.Error, Program.FileName, token));
					}
					if (tokens[i+1].type != TokenType.LBrace)
					{
						Program.Errors.Add(new($"expected '{{' but got {tokens[i+1].value}", ErrorSeverity.Error, Program.FileName, token));
					}
					if (currentBranch.Count > 1)
					{
						Program.Errors.Add(new($"expected '}}' but got {tokens[i].value}", ErrorSeverity.Error, Program.FileName, token));
					}
					ParseTreeBranch branch = new(tokens[i], BranchType.Section);
					currentBranch.Add(branch);
					currentBranch.Last().Branches.Add(branch);
				}
				else if (token.type == TokenType.Label)
				{
					ParseTreeBranch branch = new(token, BranchType.Label);
					currentBranch.Add(branch);
					currentBranch.Last().Branches.Add(new(token, BranchType.Label));
				}
				else if (token.type == TokenType.EndOfFile)
				{
					if (currentBranch.Count > 1)
					{
						Program.Errors.Add(new($"expected '}}' but got end of file", ErrorSeverity.Error, Program.FileName, token));
					}
				}
				else
				{

				}

				i++;
			}



			return new ParseTreeBranch();
		}

		public enum ArgType : int
		{
			NONE,
			SizeType,
			IntLit,
			MemRef,
			Name,
			Call,
		}

		public enum LeafType: int
		{
			NONE,
			VarDecl,
			Assign,
			UnaryOp,
			BinaryOp,
			Call,
		}

		public enum BranchType : int
		{
			NONE,
			Program,
			Section,
			Label
		}


		public class ParseTreeBranch
		{
			public BranchType Type;
			public string Value;
			public List<ParseTreeBranch> Branches { get; set; }
			public List<ParseTreeLeaf> Leaves { get; set; }
			public int Column {  get; set; }
			public int Line { get; set; }

			public ParseTreeBranch(Token token, BranchType type = BranchType.NONE)
			{
				Type = type;
				Value = token.value;
				Branches = [];
				Leaves = [];
				Column = token.column;
				Line = token.line;
			}

			public ParseTreeBranch(BranchType type = BranchType.NONE, string value = "", int column = 0, int line = 0)
			{
				Type = type;
				Value = value;
				Branches = [];
				Leaves = [];
				Column = column;
				Line = line;
			}

			public ParseTreeBranch(BranchType type, string value, List<ParseTreeBranch> branches, List<ParseTreeLeaf> leaves, int column = 0, int line = 0)
			{
				Type = type;
				Value = value;
				Branches = branches;
				Leaves = leaves;
				Column = column;
				Line = line;
			}
		}

		public class ParseTreeLeaf
		{
			public LeafType Type { get; set; }
			public List<ParseTreeArgument> Arguments {  get; set; }
			public string Value { get; set; }

			/// <summary>
			/// how many characters after the start of the line is this token's first character
			/// </summary>
			public int Column { get; set; }

			/// <summary>
			/// the line # in the asmpp document
			/// </summary>
			public int Line { get; set; }

			public ParseTreeLeaf(LeafType type, List<ParseTreeArgument> arguments, string value = "", int column = 0, int line = 0)
			{
				Type = type;
				Arguments = arguments;
				Value = value;
				Column = column;
				Line = line;
			}
		}


		public class ParseTreeArgument
		{
			public ArgType Type { get; set; }
			public string Value { get; set; }
			public int Column { get; set; }
			public int Line { get; set; }



			public ParseTreeArgument(ArgType type, string value = "", int column = 0, int line = 0)
			{
				Type = type;
				Value = value;
				Column = column;
				Line = line;
			}
		}
	}

}
