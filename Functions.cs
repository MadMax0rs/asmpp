using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Linq;
using System.Numerics;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace asmpp
{
	internal partial class Functions
	{
		[GeneratedRegex(@"[a-zA-Z0-9]")]
		private static partial Regex AlhpaNumericRegex();

		[GeneratedRegex(@"^[_a-zA-Z][_@a-zA-Z0-9]*$")]
		private static partial Regex ValidNameRegex();


		public static int FindNextNonWhitespace(List<Token> tokensIn, int currentIndex)
		{
			// <2 chars | Is whitespace | Output
			// ---------|---------------|-------
			// False    | False         | False
			// False    | True          | False, Error(Should not have whitespace as the first character of a token's value
			// True     | False         | False
			// True     | True          | True
			while (tokensIn[currentIndex].value.Length < 2 && char.IsWhiteSpace(tokensIn[currentIndex].value[0]) && currentIndex < tokensIn.Count)
			{
				currentIndex++;
			}
			return currentIndex;
		}
		public static int FindLastNonWhitespace(List<Token> tokensIn, int currentIndex)
		{
			// <2 chars | Is whitespace | Output
			// ---------|---------------|-------
			// False    | False         | False
			// False    | True          | False, Error(Should not have whitespace as the first character of a token's value
			// True     | False         | False
			// True     | True          | True
			while (tokensIn[currentIndex].value.Length < 2 && char.IsWhiteSpace(tokensIn[currentIndex].value[0]) && currentIndex >= 0)
			{
				currentIndex--;
			}
			return currentIndex;
		}

		public static bool IsVar(string var)
		{
			for (int i = 0; i < Program.Vars.Count; i++)
			{
				if (var == Program.Vars[i].name)
				{
					return true;
				}
			}
			return false;
		}

		public static TokenType StringToType(string value)
		{
			TokenType register = Registers.RegisterToType(value, TokenType.None);
			return
				register != TokenType.None ? register :
				IsVar(value) ? TokenType.MemoryAddress :
				int.TryParse(value, out _) ? TokenType.IntLit :
				throw new Exception($"Error: Unknown symbol {value}");
		}

		public static TokenType StringToType(string value, TokenType defaultType)
		{
			TokenType register = Registers.RegisterToType(value, TokenType.None);
			return
				register != TokenType.None ? register :
				IsVar(value) ? TokenType.MemoryAddress :
				int.TryParse(value, out _) ? TokenType.IntLit :
				defaultType;
		}

		public static TokenType TokenToType(Token token, TokenType defaultType)
		{
			return StringToType(token.value, defaultType);
		}

		public static TokenType TokenToType(Token token)
		{
			try
			{
				return StringToType(token.value);
			}
			catch
			{
				throw new Exception($"Error at {token.line}:{token.column}: Unknown symbol '{token.value}'");
			}
		}

		/// <summary>
		/// 
		/// </summary>
		/// <param name="num"></param>
		/// <returns>The minimum number if bits needed to store a given number</returns>
		public static uint NumBitsForInt(uint num)
		{
			return num == 0 ? 1 : (uint)(BitOperations.Log2(num) + 1);
		}

		public static int? TryParseInt(string str)
		{
			// Try to parse as base 10 without prefix
			if (int.TryParse(str, out int output))
			{
				return output;
			}
			// Otherwise, if it doesnt have a prefix, its not a valid integer literal
			else if (str[0] != '0')
			{
				return null;
			}

			try
			{
				return str[1] switch
				{
					'x' => Convert.ToInt32(str[2..], 16),
					'b' => Convert.ToInt32(str[2..], 2),
					_ => throw new Exception("Error: Unknown integer literal pattern \"str\"")
				};
			}
			catch
			{
				return null;
			}
		}

		public static bool IsAlphanumeric(string str)
		{
			return AlhpaNumericRegex().IsMatch(str);
		}
		public static bool IsValidName(string str)
		{
			return ValidNameRegex().IsMatch(str);
		}

		public static bool CheckCommandLineOptions(CommandLineOptions option)
		{
			return (Program.selectedCommandLineOptions & (uint)option) > 0;
		}
	}
}
