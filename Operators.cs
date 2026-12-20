using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Security.AccessControl;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace asmpp
{
	public class Operators
	{
		private enum OperandType : byte
		{
			unknownSymbol,
			register,
			/// <summary>
			/// a location in memory, but not the memory at the location
			/// </summary>
			memoryAddress,
			/// <summary>
			/// the memory at a specified location
			/// </summary>
			memoryReference,
			/// <summary>
			/// integer litteral
			/// </summary>
			int_lit
		}

		// https://en.wikipedia.org/wiki/X86_instruction_listings

		public static string MovAddSubAndOrXorTest(Token left, Token right, string operation)
		{
			// 0 = unknown symbol, 1 = register, 2 = memory location, 3 = memory reference
			OperandType leftType =
				left.type == TokenType.MemoryReference ? OperandType.memoryReference :

				// If left hand operand is a memory location
				left.type == TokenType.MemoryAddress ?
				throw new Exception($"Error at {left.line}:{left.line}: Left hand parameter cannot be a memory location") :

				Registers.IsRegister(left.value) ? OperandType.register :

				// Left hand parameter is an inager literal
				int.TryParse(left.value, out int _) ?
				throw new Exception($"Error at {left.line}:{left.column}: Left hand parameter cannot be an integer literal") :

				// If left param is an unknown symbol
				throw new Exception($"Error at {left.line}:{left.column}: Unknown symbol {left.value}");

			OperandType rightType =
				right.type == TokenType.MemoryReference ? OperandType.memoryReference :
				right.type == TokenType.MemoryAddress ? OperandType.memoryAddress :
				Registers.IsRegister(right.value) ? OperandType.register :
				int.TryParse(right.value, out int _) ? OperandType.int_lit :
				// Right hand parameter is not a register, integer literal or a reserved space in memory
				throw new Exception($"Error at {right.line}:{right.column}: Unknown symbol {right.value}");

			// Cannot move from one memory location directly to another
			if ((leftType == OperandType.memoryReference) && (rightType == OperandType.memoryReference))
			{
				// Both operands are memory addresses
				throw new Exception($"Error at {right.line}:{right.column}: Both operands connot be memory locations");
			}

			// Both operands must be the same number of bytes
			else if (left.size != Registers.NumBytes(right))
			{
				throw new Exception($"Error at {right.line}:{right.column}: size of right hand operand must match the left");
			}
			else if ((rightType == OperandType.int_lit && (uint)Math.Pow(2, (double?)left.sizeBits ?? -1.0d) < uint.Parse(right.value)) || (rightType != OperandType.int_lit && left.sizeBits != right.sizeBits))
			{
				throw new Exception($"Error at {left.line}:{left.column}: Size missmatch between '{left.value}' and '{right.value}'");
			}

			string output = $"{operation} ";
			// Operation is good and passed all checks

			output += leftType switch
			{
				// Left hand operand is a register
				// Left hand operand is a memory address
				OperandType.register or OperandType.memoryAddress
					=> $"{right.value}, ",

				// Left hand operand is a reference to piece of memory
				OperandType.memoryReference
					=> $"{right.sizeType}[{right.value}], ",

				// Default
				_ => throw new Exception("Error: Unknown operand type"),
			};
			output += rightType switch
			{
				// Right hand operand is an intager litteral
				// Right hand operand is a register
				// Right hand operand is a memory address
				OperandType.int_lit or OperandType.register or OperandType.memoryAddress
					=> right.value,

				// Right hand operand is a reference to piece of memory
				OperandType.memoryReference
					=> $"[{right.value}]",

				// Default
				_ => throw new Exception("Error: Unknown operand type"),
			};
			return output + '\n';
		}

		// mov, add, and sub can have same operands, only difference is the operator
		public static string Mov(Token left, Token right)
		{
			return MovAddSubAndOrXorTest(left, right, "mov");
		}
		public static string Add(Token left, Token right)
		{
			return MovAddSubAndOrXorTest(left, right, "add");
		}
		public static string Sub(Token left, Token right)
		{
			return MovAddSubAndOrXorTest(left, right, "sub");
		}
		public static string And(Token left, Token right)
		{
			return MovAddSubAndOrXorTest(left, right, "and");
		}
		public static string Or(Token left, Token right)
		{
			return MovAddSubAndOrXorTest(left, right, "or");
		}
		public static string Xor(Token left, Token right)
		{
			return MovAddSubAndOrXorTest(left, right, "xor");
		}
		public static string Test(Token left, Token right)
		{
			return MovAddSubAndOrXorTest(left, right, "test");
		}


		public static string DivMul(Token left, Token right, string operation)
		{
			Registers.RegisterSizes requiredSize = (Program.selectedCommandLineOptions & (uint)CommandLineOptions.x64) == 0 ? Registers.RegisterSizes._16 : Registers.RegisterSizes._32;

			string aReg = Registers.ConvertRegisterSize("rax", requiredSize);
			string aRegLarge = Registers.ConvertRegisterSize("rax", Functions.CheckCommandLineOptions(CommandLineOptions.x64) ? Registers.RegisterSizes._64 : Registers.RegisterSizes._32);
			string bReg = Registers.ConvertRegisterSize("rbx", requiredSize);
			string bRegLarge = Registers.ConvertRegisterSize("rbx", Functions.CheckCommandLineOptions(CommandLineOptions.x64) ? Registers.RegisterSizes._64 : Registers.RegisterSizes._32);

			if (left.type == TokenType.IntLit)
			{
				throw new Exception($"Error at {left.line}:{left.column}: Left hand operand cannot be an intager literal");
			}
			if (left.type == TokenType.MemoryAddress)
			{
				throw new Exception($"Error at {left.line}:{left.column}: Left hand operand cannot be a memory address");
			}
			if (
				Registers.Size(left.value) != requiredSize ||
				(
					right.type != TokenType.IntLit &&
					right.type != TokenType.MemoryAddress && 
					right.type != TokenType.MemoryReference &&
					Registers.Size(right.value) != requiredSize
				)
			)
			{
				throw new Exception($"Error at {left.line}:{left.column}: Operands must be {(Functions.CheckCommandLineOptions(CommandLineOptions.x64) ? "32" : "64")}-bit in {(Functions.CheckCommandLineOptions(CommandLineOptions.x64) ? "x86" : "x64")} mode");
			}

			string pushStatements = String.Empty;
			string popStatements = String.Empty;


			right.value = right.type switch
			{
				// Memory reference
				TokenType.MemoryReference
					=> $"{right.sizeType}[{right.value}]",

				// Register
				_ => right.value
			};

			// if left is not rax, eax, ax, al, or ah (not an 'a' register)
			// if something breaks here, change back to: !Regex.IsMatch(left.value[^2..], @"(a)[xlh]*&")
			if (!Registers.IsRegister(left) || left.value[^2] != 'a')
			{
				pushStatements +=
					$"push {aRegLarge}\n" +
					$"mov {aReg}, {left.value}\n";
				popStatements =
					$"mov {left.value}, {aReg}\n" +
					$"pop {aRegLarge}\n" +
					popStatements;
			}

			if (right.type == TokenType.IntLit)
			{
				pushStatements +=
					$"push {bRegLarge}\n" +
					$"mov {bReg}, {right.value}\n";
				popStatements = $"pop {bRegLarge}\n" + popStatements;
				right.value = bReg;
			}

			// TODO: Currently working HERE!!!

			return
				pushStatements +
				$"{operation} {right.value}\n" +
				popStatements;
		}

		// div and mul can have same operands, only difference is the operator
		public static string Div(Token operand)
		{
			return DivMul(operand, new(), "div");
		}
		public static string Mul(Token operand)
		{
			return DivMul(operand, new(), "mul");
		}


		public static string IncDecNot(Token operand, string operation)
		{
			if (operand.type == TokenType.MemoryAddress)
			{
				throw new Exception($"Error at {operand.line}:{operand.column}: operand '{operand.value}' cannot be a memory address");
			}
			else if (operand.type == TokenType.IntLit)
			{
				throw new Exception($"Error at {operand.line}:{operand.column}: operand '{operand.value}' cannot be an inager litteral");
			}

			string output = $"{operation} {operand.type switch
			{
				// Memory reference
				TokenType.MemoryReference
					=> $"{operand.sizeType}[{operand.value}]",

				// Register
				_ => operand.value
			}}";

			return output;
		}

		public static string Inc(Token operand)
		{
			return IncDecNot(operand, "inc");
		}
		public static string Dec(Token operand)
		{
			return IncDecNot(operand, "dec");
		}
		public static string Not(Token operand)
		{
			return IncDecNot(operand, "not");
		}

		public static string ShlShr(Token left, Token right, string operation)
		{
			if (right.type != TokenType.IntLit)
			{
				throw new Exception($"Error at {right.line}:{right.column}: Right hand operand must be an intager litteral");
			}
			if (!Registers.IsRegister(left) && left.type != TokenType.MemoryReference)
			{
				throw new Exception($"Error at {left.line}:{left.column}: Left hand operand must be a register or memory reference");
			}
			if (left.type == TokenType.MemoryReference && left.size == null)
			{
				throw new Exception($"Error at {left.line}:{left.column}: Operation size not specified");
			}

			// Passed all checks
			string output = $"{operation} {left.type switch
			{
				// Memory reference
				TokenType.MemoryReference
					=> $"{left.sizeType}[{left.value}]",

				// Register
				_ => left.value
			}}, {right.value}";

			return output;
		}
		public static string Shl(Token left, Token right)
		{
			return ShlShr(left, right, "shl");
		}
		public static string Shr(Token left, Token right)
		{
			return ShlShr(left, right, "shr");
		}
	}
}
