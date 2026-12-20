using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.Design;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace asmpp
{
	internal class Lexer
	{
		public static List<Token> Lex(string src)
		{
			List<Token> tokens = [];
			int charIndex = 0;
			int column = 0;
			int line = 0;
			while (charIndex < src.Length)
			{
				// Whitespaces
				if (char.IsWhiteSpace(src[charIndex]))
				{
					if (src[charIndex] == '\n')
					{
						line++;
						column = 0;
					}
				}
				// Comments
				else if (src[charIndex..(charIndex + 2)] == "//")
				{
					// Allow the whitespace check to handle newlines
					//					vv
					while (src[charIndex + 1] is not ('\n' or '\r'))
					{
						charIndex++;
						column++;
					}
				}
				// Chars
				else if (src[charIndex] == ';')
				{
					tokens.Add(new Token(TokenType.Semi, ";", _column: column, _line: line));
				}
				else if (src[charIndex] == '(')
				{
					tokens.Add(new Token(TokenType.LParen, "(", _column: column, _line: line));
				}
				else if (src[charIndex] == ')')
				{
					tokens.Add(new Token(TokenType.RParen, ")", _column: column, _line: line));
				}
				else if (src[charIndex] == '{')
				{
					tokens.Add(new Token(TokenType.LBrace, "{", _column: column, _line: line));
				}
				else if (src[charIndex] == '}')
				{
					tokens.Add(new Token(TokenType.RBrace, "}", _column: column, _line: line));
				}
				else if (src[charIndex] == '[')
				{
					tokens.Add(new Token(TokenType.LBrack, "[", _column: column, _line: line));
				}
				else if (src[charIndex] == ']')
				{
					tokens.Add(new Token(TokenType.RBrack, "]", _column: column, _line: line));
				}
				// Int Literal
				else if (char.IsNumber(src[charIndex]))
				{
					int start = charIndex;
					// if hex or bin string, include the 'x' or 'b' in int literal
					if (src[charIndex + 1] is ('x' or 'b')) charIndex++;

					while (char.IsNumber(src[charIndex + 1])) charIndex++;
					tokens.Add(new Token(TokenType.IntLit, src[start..(charIndex+1)], _column: column, _line: line));
					column += charIndex - start;
				}
				// Quote
				else if (src[charIndex] is ('"' or '\''))
				{
					int start = charIndex;
					charIndex++;

					while (src[charIndex] != src[start])
					{
						if (src[charIndex] == '\\') charIndex++;
						charIndex++;
					}
					tokens.Add(new Token(TokenType.StrLit, src[start..(charIndex + 1)], _column: column, _line: line));
					column += charIndex - start;
				}
				// Operators
				else if (src[charIndex..(charIndex+3)] is ("<<=" or ">>="))
				{
					tokens.Add(new Token(TokenType.Operator, src[charIndex..(charIndex + 3)], _column: column, _line: line));

					charIndex += 2;
					column += 2;
				}
				// "=>" is used for renaming registers e.g. foo => rbx // renames rbx to foo within the current scope
				//																										Inline Operators (not recommended)
				//																													 vvvvvvvvvvvv
				else if (src[charIndex..(charIndex + 2)] is ("+=" or "-=" or "*=" or "/=" or "^=" or "|=" or "&=" or "++" or "--" or "<<" or ">>" or "=>"))
				{
					tokens.Add(new Token(TokenType.Operator, src[charIndex..(charIndex+2)], _column: column, _line: line));

					charIndex++;
					column++;
				}
				// "Inline Operators" are allowed but not recommended as, when compiled, they use the stack to ensure their operands aren't affected (can be inefficient)
				//								   vvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvv
				else if (src[charIndex] is ('=' or '+' or '-' or '*' or '/' or '^' or '|' or '&' or '!'))
				{
					tokens.Add(new Token(TokenType.Operator, src[charIndex].ToString(), _column: column, _line: line));
				}
				// Keywords
				else if (Functions.IsValidName(src[charIndex].ToString()))
				{
					int start = charIndex;

					while (Functions.IsValidName(src[start..(charIndex+2)]))
					{
						charIndex++;
					}

					TokenType tokenType = (src[start..(charIndex+1)]).ToLower() switch
					{
						// TODO: Ensure all keywords are here
						"extern" => TokenType.Extern,
						"section" => TokenType.Section,
						"global" => TokenType.Global,
						"label" => TokenType.Label,
						"call" => TokenType.FuncCall,
						"return" => TokenType.Return,
						"data" or "vars" or "prgm" => TokenType.SectionLabel,
						"byte" or "word" or "dword" or "qword" or "tword" or "oword" or "yword" or "zword" => TokenType.SizeType,
						_ => TokenType.Name
					};

					tokens.Add(new Token(tokenType, src[start..(charIndex+1)], _column: column, _line: line));

					column += charIndex - start;
				}
				else
				{
					tokens.Add(new Token(TokenType.None, src[charIndex].ToString(), _column: column, _line: line));
				}
				charIndex++;
				column++;
			}

			tokens.Add(new(TokenType.EndOfFile, _column: column, _line: line));
			return tokens;
		}
	}
}
