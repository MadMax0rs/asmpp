// See https://aka.ms/new-console-template for more information
using asmpp;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.IO.Enumeration;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace asmpp
{
	internal partial class Program
	{
		[GeneratedRegex(@"^[a-zA-Z_][a-zA-Z0-9_#@]*$")]
		private static partial Regex LabelRegex();

		[GeneratedRegex(@"([\s'""{}\(\)\[\],;\\=*/=\-+<>&|^])")]

		private static partial Regex SplitStringRegex();

		public static string PrgmString = "";
		private static string fileName = "";
		public static string FileName
		{
			get { return fileName; }
		}
		public static List<Token> Tokens = [];
		public static List<Var> Vars = [];
		public static List<Error> Errors = [];
		public static string Output = "";

		public static string entryPoint = "";

		public static uint selectedCommandLineOptions = 0b_0000;
		static void Main(string[] args)
		{
		// ----------------
		//	TEST
		// ----------------
			string testt = Operators.DivMul(new(TokenType._16BitRegister, "cx"), new(TokenType.IntLit, $"{Functions.TryParseInt("0x0F")}"), "mul");



		// ----------------
		//	ACTUAL START
		// ----------------

			// Check for correct command line args
			if (args.Length <= 0)
			{
				Console.WriteLine("Error: no filePath given, type asmpp -? for help");
				return;
			}

			// Check for help args
			if (args[0] == "-?")
			{
				Console.WriteLine("asmpp help:\nasmpp <File Path> \t\tcompile asmpp file\nasmpp -?\t\t print the asmpp help page");
				return;
			}

			string filePath = args[0];
			fileName = Path.GetFileName(filePath);

			// Check the .asmpp source file actually exists
			if (!File.Exists(filePath))
			{
				Console.WriteLine($"Error: File at path {filePath} does not exist");
				return;
			}


			// Start i at 1 to exclude the filepath
			for (int i = 1; i < args.Length; i++)
			{
				switch (args[i])
				{
					// Show stacktrace in error output
					case "-st":
						selectedCommandLineOptions |= (uint)CommandLineOptions.ShowStacktrace;
						break;
					// Set entry point for ASM++ script
					case "-entry":
						i++;
						if (i == args.Length)
						{
							throw new Exception("Error in asmpp invocation: no entrypoint given, please use '-entry entryPointName' to define an entry point");
						}
						if (!LabelRegex().IsMatch(args[i]))
						{
							throw new Exception("Error in asmpp invocation: Labels can start with a-z, A-Z, or _, and also contain 0-9, #, and @");
						}
						entryPoint = args[i];
						selectedCommandLineOptions |= (uint)CommandLineOptions.EntryPointDefined;
						break;
					case "-x86":
						// TODO: Implement ability to compile for 32 and 64-bit
						break;
					case "-x64":
						break;

					default:
						Console.WriteLine($"unrecognized command line argument {args[i]}");
						return;
				}
			}
			if ((selectedCommandLineOptions & (uint)CommandLineOptions.EntryPointDefined) != (uint)CommandLineOptions.EntryPointDefined)
			{
				throw new Exception("Error in asmpp invocation: no entrypoint given, please use '-entry entryPointName' to define an entry point");
			}

			PrgmString = File.ReadAllText(filePath);
			List<Token> tokens = Lexer.Lex(PrgmString);
			foreach (Token token in tokens)
			{
				Console.WriteLine($"{token.type}({token.value})");
			}
			//try
			//{
			//	List<Token> tokens = SplitString(PrgmString);
			//	Tokens = Tokenize(tokens);
			//	Output = TokensToAsm(Tokens, PrgmString);
			//	string compiledPath = args[0][..^2];
			//	if (File.Exists(compiledPath))
			//	{
			//		File.Delete(compiledPath);
			//	}
			//	File.Create(compiledPath).Close();
			//	File.WriteAllText(compiledPath, Output);
			//}
			//catch (Exception e)
			//{
			//	Output = $"{e.Message}";
			//	if ((selectedCommandLineOptions & (uint)CommandLineOptions.showStacktrace) == 0b_0001)
			//	{
			//		Output += $"\nStacktrace:\n{e.StackTrace}";
			//	}
			//}
			//try
			//{
			//	Console.Write($"{Output}\n");
			//}
			//catch (Exception e)
			//{
			//	Console.WriteLine(e.Message);
			//}
			return;
		}

		public static List<Token> SplitString(string code)
		{
			code = code.Replace("\r\n", "\n");
			string[] splitCode = [.. SplitStringRegex().Split(code).Where(s => s != "")];
			List<Token> tokens = [];
			int line = 1;
			int column = 0;

			for (int i = 0; i < splitCode.Length; i++)
			{
				string str = splitCode[i];
				if (str == "\n")
				{
					line++;
					column = 0;
					continue;
				}
				Token currentToken = new(_value: str, _column: column, _line: line);
				column += str.Length;
				currentToken.columnEnd = column;
				tokens.Add(currentToken);
			}

			return tokens;
		}

		[Obsolete("Use Lexer.Lex, Parser, and ErrorCheck")]
		public static List<Token> Tokenize(List<Token> tokensIn)
		{
			List<Token> tokensOut = [];
			bool stringLiteral = false;
			bool escapeChar = false;
			bool arg = false;
			Token currentToken = new(_column: 0, _line: 0);
			int lastCheckedToken = -1;

			for (int i = 0; i < tokensIn.Count; i++)
			{
				if (tokensIn[i].value == String.Empty)
				{
					throw new Exception("Error: Why did I find a blank string... blank strings should've been removed... 😬😬😬");
				}

				if (stringLiteral)
				{
					if (tokensIn[i].value == @"[\\][rnts""]" && !escapeChar)
					{
						currentToken.value = Regex.Unescape(currentToken.value);
						tokensOut.Add(currentToken);
						stringLiteral = false;
						continue;
					}
					escapeChar = false;
					if (tokensIn[i].value.EndsWith('\\'))
					{
						escapeChar = true;
					}
					currentToken.value += tokensIn[i].value;
					currentToken.columnEnd = tokensIn[i].columnEnd;

					continue;
				}
				// Set current token after string literal so that, when dealing with a string literal, it keeps its value, start, and line
				currentToken = tokensIn[i];
				int next;
				int j = 0;
				switch (tokensIn[i].value)
				{
					// Keywords
					case "extern":
						next = Functions.FindNextNonWhitespace(tokensIn, i + 1);
						currentToken = tokensIn[next];
						currentToken.type = TokenType.Extern;
						tokensOut.Add(currentToken);
						i = next;
						break;

					case "return":
						next = Functions.FindNextNonWhitespace(tokensIn, i + 1);
						currentToken = tokensIn[next];
						currentToken.type = TokenType.Return;
						tokensOut.Add(currentToken);
						i = next;
						break;

					case "section":
						next = Functions.FindNextNonWhitespace(tokensIn, i + 1);
						currentToken = tokensIn[next];
						currentToken.type = TokenType.Section;
						tokensOut.Add(currentToken);
						i = next;
						break;

					case "global":
						currentToken.type = TokenType.Global;
						tokensOut.Add(currentToken);
						break;
					case "label":
						next = Functions.FindNextNonWhitespace(tokensIn, i + 1);
						currentToken = tokensIn[next];
						currentToken.type = TokenType.Label;
						tokensOut.Add(currentToken);
						i = next;
						break;

					case "(":
						currentToken.type = TokenType.LParen;
						tokensOut.Add(currentToken);
						arg = true;
						j = 1;
						while (tokensIn[i - j].value.Length < 1 || !char.IsWhiteSpace(tokensIn[i - j].value[0]))
						{
							if (i - j <= 0)
							{
								throw new Exception($"Error at symbol '(' at {currentToken.line}:{currentToken.column}: Unable to find function name to call");
							}
							j++;
						}
						j--;
						currentToken = tokensIn[i - j];
						currentToken.type = TokenType.FuncCall;
						tokensOut.Insert(tokensOut.Count - 1, currentToken);
						break;
					case ")":
						if (tokensOut[^1].type != TokenType.LParen && tokensOut[^1].type != TokenType.Arg)
						{
							throw new Exception($"Error at {currentToken.line}:{currentToken.column}: Unexpected symbol ')'");
						}
						currentToken.type = TokenType.RParen;
						tokensOut.Add(currentToken);
						arg = false;
						break;

					case "[":
						// TODO: Double check case is correct
						Token lastKeyword = tokensIn[Functions.FindLastNonWhitespace(tokensIn, i - 1)];
						int varIndex = Functions.FindNextNonWhitespace(tokensIn, i + 1);
						Token var = tokensIn[varIndex];
						// If the last non-whitespace is a valid sized type(byte, word, etc.)
						if (Consts.SizedTypes.Contains(lastKeyword.value))
						{
							lastKeyword.type = TokenType.SizeType;
							tokensOut.Add(lastKeyword);
							var.size = (uint?)Consts.NumBytes(lastKeyword.value, 1);
							var.sizeBits = var.size * 8;
							var.sizeType = lastKeyword.value;
						}
						else
						{
							var.size = null;
						}



						var.type = TokenType.MemoryReference;
						tokensOut.Add(var);

						i = Functions.FindNextNonWhitespace(tokensIn, varIndex + 1);
						if (tokensIn[i].value != "]")
						{
							throw new Exception($"Error at {tokensIn[i].line}:{tokensIn[i].column}: Expected ']' but got {tokensIn[i].value}");
						}
						i++;

						break;
					case "]":
						throw new Exception($"Error at {tokensIn[i].line}:{tokensIn[i].column}: Unexpected ']'");

					case ",":
						if (!arg)
						{
							throw new Exception($"Error at symbol ',' at {currentToken.line}:{currentToken.column}: Unexpected symbol ','");
						}

						break;

					// Semicolon(;) - End of line
					case ";":
						currentToken.type = TokenType.Semi;
						tokensOut.Add(currentToken);
						break;

					// Double Quote(") - Start string literal
					case "\"":
						stringLiteral = true;
						currentToken.type = TokenType.StrLit;
						break;
					// Ingore Characters({}) - Chars that hold no real purpose for the final compilation, but could still cause errors if used incorrectly
					case "{":
					case "}":
						currentToken.type = TokenType.IgnoreChar;
						tokensOut.Add(currentToken);
						break;
					// Whitespace characters
					case " ":
					case "\t":
					case "\n":
					case "\r":
					case "\v":
						continue;
					// Operators
					case "!":
						// ex. !eax

						currentToken.type = TokenType.Operator;
						tokensOut.Add(currentToken);

						i = Functions.FindNextNonWhitespace(tokensIn, i + 1);
						currentToken = tokensIn[i];
						currentToken.type = Functions.StringToType(currentToken.value, TokenType.None);
						tokensOut.Add(currentToken);

						break;
					case "<":
					case ">":
						currentToken.value += tokensIn[i + 1].value;

						if (currentToken.value != "<<" && currentToken.value != ">>")
						{
							throw new Exception($"Error at {currentToken.line}:{currentToken.column}: Unknown operator '{currentToken.value}'");
						}

						j = 2;
						i++;

						goto case "=";
					case "+":
						if (tokensIn[i + 1].value == "+")
						{
							// TODO: Currently working here
							currentToken.value = "++";
							currentToken.type = TokenType.Operator;
							tokensOut.Add(currentToken);

							currentToken = tokensIn[Functions.FindLastNonWhitespace(tokensIn, i - 1)];
							currentToken.type = Functions.StringToType(currentToken.value);
							tokensOut.Add(currentToken);
							i++;
							break;
						}

						goto case "/";
					case "-":
						if (tokensIn[i + 1].value == "-")
						{
							currentToken.value = "--";
							currentToken.type = TokenType.Operator;
							tokensOut.Add(currentToken);

							currentToken = tokensIn[Functions.FindLastNonWhitespace(tokensIn, i - 1)];
							currentToken.type = Functions.StringToType(currentToken.value);
							tokensOut.Add(currentToken);
							i++;
						}
						else
						{
							goto case "/";
						}
						break;
					case "&":
					case "|":
					case "^":
					case "*":
					case "/":
						j = 2;
						if (tokensIn[i + 1].value == "=")
						{
							currentToken.value += "=";
							i++;
							goto case "=";
						}
						else
						{
							throw new Exception($"Error at {currentToken.line}:{currentToken.column}: Unknown operator '{currentToken.value}{tokensIn[i + 1].value}'");
						}
					case "=":
						{
							j = (j == 2) ? 2 : 1;

							if (i - j < 2)
							{
								// Impossible to have left operand
								throw new Exception($"Error at {currentToken.line}:{currentToken.column}: no specified register to write to");
							}

							currentToken.type = TokenType.Operator;

							Token leftOperand = tokensIn[Functions.FindLastNonWhitespace(tokensIn, i - j)];
							leftOperand.type = Functions.StringToType(leftOperand.value, TokenType.None);

							// Adds tokens to tokenOut on order: operator, leftOperand, rightOperand
							tokensOut.Add(currentToken);
							tokensOut.Add(leftOperand);

							// currentToken = rightOperand;
							currentToken = tokensIn[Functions.FindNextNonWhitespace(tokensIn, i + 1)];

							currentToken.type = Functions.StringToType(currentToken.value, TokenType.None);

							tokensOut.Add(currentToken);
							i++;
							break;
						}
					default:
						if (arg)
						{
							currentToken.type = TokenType.Arg;
						}
						/*if (Functions.IsVar(currentToken.value))
						{
							currentToken.type = TokenType.memoryAddress;
						}*/

						currentToken.type = Functions.StringToType(currentToken.value, TokenType.None);

						if (currentToken.type == TokenType.IntLit)
						{
							currentToken.sizeBits = Functions.NumBitsForInt(uint.Parse(currentToken.value));
						}

						// token type is TokenType.none by default
						//tokensOut.Add(currentToken);
						break;
				}

				lastCheckedToken = i;
			}

			return tokensOut;
		}


		public static string TokensToAsm(IList<Token> tokens, string code)
		{
			string output = "";
			List<TokenType> expectType = [];
			string currentFuncCall = "";
			Stack currentSectionStack = new();
			currentSectionStack.Push(SectionType.None);
			string args = "";
			for (int i = 0; i < tokens.Count; i++)
			{
				Token token = tokens[i];
				if (expectType.Count > 0)
				{
					if (expectType[0] != token.type)
					{
						throw new Exception($"Error at {token.line}:{token.column}: expected '{Consts.TokenTypeStrings[(int)expectType[0]]}' but got '{token.value}'");
					}
					expectType.RemoveAt(0);
				}
				if (currentSectionStack.Count > 0 && (SectionType)(currentSectionStack.Peek() ?? SectionType.None) == SectionType.Vars)
				{
					switch (token.type)
					{
						case TokenType.SizeType:
							expectType.Add(TokenType.IntLit);
							expectType.Add(TokenType.None);
							expectType.Add(TokenType.Semi);
							// args = "dword ";
							args = $"{Consts.SizedTypesBss[Array.IndexOf(Consts.SizedTypes, token.type)]} ";
							break;
						case TokenType.IntLit:
							// args = "dword 1";
							args += $"{token.type}";
							break;
						case TokenType.None:
							// output += "stdOutHandle resd 1
							output += $"{token.value} {args}\n";
							args = "";
							Vars.Add(new Var());
							break;
						case TokenType.Semi:
							break;
						case TokenType.Label:
							if (!LabelRegex().IsMatch(token.value))
							{
								throw new Exception($"Error at {token.line}:{token.column}: Label \"{token.value}\" is invalid, labels can start with a-z, A-Z, or _, and also contain 0-9, #, and @");
							}
							break;
						default:
							throw new Exception($"Error at {token.line}:{token.column}: Expected a sized type (byte, word, dword, qword, etc.), but got '{token.value}'");
					}
					continue;
				}
				switch (token.type)
				{
					case TokenType.Extern:
						if (currentSectionStack.Count != 1)
						{
							throw new Exception($"Error at {token.line}:{token.column}: externs must be defined outside of any section");
						}
						expectType.Add(TokenType.Semi);
						output += $"extern {token.value}\n";
						break;
					case TokenType.Return:
						if ((SectionType)(currentSectionStack.Peek() ?? SectionType.None) != SectionType.Prgm)
						{
							throw new Exception($"Error at {token.line}:{token.column}: Invalid keyword in current section \"{currentSectionStack.Peek()}\"");
						}
						if (i + 2 < tokens.Count && tokens[i + 2].type == TokenType.Semi)
						{
							output += $"push {tokens[i + 1].value}\nret\n";
						}
						else if (tokens[i + 1].type == TokenType.Semi)
						{
							output += "ret\n";
						}
						else
						{
							throw new Exception(
								$"Error: missing semicolon on line {tokens[i + 2].line}\n" +
								$"return {tokens[i + 1].value}");
						}
						i += 2;
						break;
					case TokenType.Section:
						if (tokens[i + 1].value != "{")
						{
							throw new Exception(
								$"Error at {token.line}:{token.column}: Expected '{{' but got '{tokens[i + 1].value}'\n" +
								$"section {tokens[i + 1].value}\n" +
								$"        {String.Concat(Enumerable.Repeat(" ", tokens[i + 1].value.Length))}^");
						}
						if ((SectionType)(currentSectionStack.Peek() ?? SectionType.None) != SectionType.None)
						{
							throw new Exception($"Error at {token.line}:{token.column}: Expected '}}' but got section");
						}
						switch (token.value)
						{
							case "data":
								output += "section .data\n";
								currentSectionStack.Push(SectionType.Data);
								break;
							case "vars":
								output += "section .bss\n";
								currentSectionStack.Push(SectionType.Vars);
								break;
							case "prgm":
								output += "section .text\n";
								currentSectionStack.Push(SectionType.Prgm);
								break;
						}
						i += 1;
						break;
					case TokenType.IntLit:
						throw new Exception(
							$"Error, random integer literal at {token.line}:{token.column}\n" +
							$"{token.value}\n" +
							String.Concat(Enumerable.Repeat("^", token.value.Length)));
					case TokenType.FuncCall:
						currentFuncCall = token.value;
						break;
					case TokenType.Global:
						if (tokens[i + 1].type != TokenType.Label)
						{
							throw new Exception($"Error at {tokens[i + 1].line}:{tokens[i + 1].column}: Expected keyword 'label' but got {tokens[i + 1].value}");
						}
						output += $"global {tokens[i + 1].value}\n";
						expectType.Add(TokenType.Label);
						break;
					case TokenType.Label:
						currentSectionStack.Push(SectionType.Label);
						output += $"{token.value}:\n";
						expectType.Add(TokenType.IgnoreChar);
						break;
					case TokenType.LParen:
						break;
					case TokenType.RParen:
						expectType.Add(TokenType.Semi);
						string joinedStr = String.Join("", args.Reverse());
						output += $"{joinedStr}call {currentFuncCall}\n";
						args = "";
						currentFuncCall = "";
						break;
					case TokenType.Arg:
						// Reverse returns an IEnumerable<char>, have to use String.Join with a blank string to convert it back to a string,
						// using ToString() returns type name
						args += String.Join("", $"push {token.value}\n".Reverse());
						break;
					case TokenType.Semi:
						//output += "\r\n";
						break;
					case TokenType.Keyword:
						//Output += token.value;
						throw new Exception($"Error at {token.line}:{token.column}: Unhandled keyword \"{token.value}\"");
					case TokenType.IgnoreChar:
						if (token.value == "}")
						{
							if (currentSectionStack.Count <= 1)//(SectionType)currentSectionStack.Peek() != SectionType.none)
							{
								throw new Exception($"Error at {token.line}:{token.column}: Unexpected symmbol '}}'");
							}
							currentSectionStack.Pop();
						}
						break;
					case TokenType.Operator:
						bool op0IsVar = !Registers.IsRegister(tokens[i + 1]);
						bool op1IsVar = !Registers.IsRegister(tokens[i + 2]);
						if (op0IsVar || op1IsVar)
						{
							switch (token.value)
							{
								case "=":
									if (op0IsVar && op1IsVar)
									{
										throw new Exception($"Error at {token.line}:{token.column}: Operator '=' cannot have 2 ");
									}
									break;
								default:
									throw new Exception($"Error at {token.line}:{token.column}: Operator '{token.value}' cannot take a ");
							}
						}
						Token left = tokens[i + 1];
						Token right = tokens[i + 2];
						switch (token.value)
						{
							case "+=":
								output += $"{Operators.Add(left, right)}\n";
								break;
							case "-=":
								output += $"{Operators.Sub(left, right)}\n";
								break;
							case "/=":
								output += $"{Operators.Div(left)}";
								/*if (!Registers.IsRegister(tokens[i + 1].value))
								{
									throw new Exception($"Error at {token.line}:{token.start}: Cannot divide a value in memory");
								}
								else if (!Registers.IsRegister(tokens[i + 2].value))
								{
									throw new Exception($"Error at {token.line}:{token.start}: Cannot divide by a value in memory");
								}
								// TODO: Improve if possible
								char? registerPrefix = '\0';
								string pushString = ""; // Contains all push statements at beginning of operation to store registers
														// and mov statements to move the correct values into the correct registers
								string movString = ""; // Contains string after div statement 
								string popString = ""; // Contains all pop statements to reset the pushed and moved registers
								string divBy = tokens[i + 2].value; // Register to devide by

								if ((selectedCommandLineOptions & (uint)CommandLineOptions.x64) == (uint)CommandLineOptions.x64)
								{
									// Compile to 64-bit
									registerPrefix = 'r';
								}
								else
								{
									// Compile to 32-bit
									registerPrefix = 'e';
								}

								// tokens[i + 1] operator tokens[i + 2]
								// eg.  eax         /=         ecx
								if (tokens[i + 1].value != $"{registerPrefix}ax")
								{
									pushString +=
										$"push {registerPrefix}ax\n" +
										$"mov {registerPrefix}ax, {tokens[i + 1].value}\n";
									movString += $"mov {tokens[i + 1]}, {registerPrefix}ax\n";
									popString += $"pop {registerPrefix}ax\n";
								}

								if (tokens[i + 2].type == TokenType.int_lit)
								{
									pushString +=
										$"push {registerPrefix}bx\n" +
										$"mov {registerPrefix}bx, {tokens[i + 2].value}\n";
									popString = $"pop {registerPrefix}bx\n" + popString;

									divBy = $"{registerPrefix}bx";
								}

								output += $"{pushString}div {divBy}\n{movString}{popString}";*/
								break;
							case "*=":
								if (!Registers.IsRegister(tokens[i + 1].value))
								{
									throw new Exception($"Error at {token.line}:{token.column}: Cannot multiply a value in memory");
								}
								else if (!Registers.IsRegister(tokens[i + 2].value))
								{
									throw new Exception($"Error at {token.line}:{token.column}: Cannot multiply by a value in memory");
								}

								// TODO: Improve if possible
								string pushString = ""; // Contains all push statements at beginning of operation to store registers
												 // and mov statements to move the correct values into the correct registers
								string movString = ""; // Contains string after div statement 
								string popString = ""; // Contains all pop statements to reset the pushed and moved registers
								string mulBy = tokens[i + 2].value; // Register to devide by
								Registers.RegisterSizes necessarySize; // but multiplication can only happen with a register of half
																	   // the size of the current program size.
																	   // ex. an x86 assembly program can only do multiplication
																	   // bewtween 2 16 bit registers
																	   // but multiplication can only happen with a register of half

								if ((selectedCommandLineOptions & (uint)CommandLineOptions.x64) == (uint)CommandLineOptions.x64)
								{
									// Compile to 64-bit
									necessarySize = Registers.RegisterSizes._32;
								}
								else
								{
									// Compile to 32-bit
									necessarySize = Registers.RegisterSizes._16;
								}

								string sizedAReg = Registers.ConvertRegisterSize("rax", necessarySize);
								string sizedBReg = Registers.ConvertRegisterSize("rbx", necessarySize);

								// tokens[i + 1] token tokens[i + 2]
								// eg.  eax       *=        ecx
								if (Registers.ConvertRegisterSize(tokens[i + 1].value, necessarySize) != sizedAReg)
								{
									pushString +=
										$"push {sizedAReg}\n" +
										$"mov {sizedAReg}, {tokens[i + 1].value}\n";
									movString += $"mov {tokens[i + 1].value}, {sizedAReg}\n";
									popString += $"pop {sizedAReg}\n";
								}

								if (tokens[i + 2].type == TokenType.IntLit)
								{
									mulBy = sizedBReg;
									pushString +=
										$"push {sizedBReg}\n" +
										$"mov {sizedBReg}, {tokens[i + 2].value}\n";
									popString = $"pop {sizedBReg}\n" + popString;
								}

								output += $"{pushString}mul {mulBy}\n{movString}{popString}";
								break;
							case "=":
								output += $"mov {tokens[i + 1].value}, {tokens[i + 2].value}\n";
								break;
							case "&=":
							// TODO: Implement operations
							case "|=":
							case "^=":
								break;
							default:
								break;
						}
						i += 2;
						break;
					case TokenType.MemoryReference:
						break;
					case TokenType.None:
					default:
						if (Registers.IsRegister(token.value))
						{
							break;
						}
						if (Functions.IsVar(token.value))
						{
							token.type = TokenType.MemoryAddress;
							// TODO: Currently working here
							token.size = token.CalcSizeBytes();
						}
						throw new Exception($"Error at {token.line}:{token.column}: Unkown keyword \"{token.value}\"");
				}
			}
			if (expectType.Count > 0)
			{
				throw new Exception($"Error: Expected '{Consts.TokenTypeStrings[(int)expectType[0]]}' but got end of file");
			}
			return output;
		}
	}


}