using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace asmpp
{
	public static class Registers
	{
		/// <summary>
		/// checks the selected command line options and returns 'e' if the program is x86, and 'r' if it's x64
		/// </summary>
		public static char ProgramRegisterPrefix { get
			{
				return (Program.selectedCommandLineOptions & (uint)CommandLineOptions.x64) switch
				{
					0 => 'e',
					_ => 'r'
				};
			}
		}
		public enum RegisterSizes : byte
		{
			none,
			_8,
			_16,
			_32,
			_64
		}
		public static readonly string[] _8Bit =
		[
			"ah", "al",
			"bh", "bl",
			"ch", "cl",
			"dh", "dl",
			"sih", "sil",
			"dih", "dil",
			"bph", "bpl",
			"sph", "spl",
			"r8h", "r8b",
			"r9h", "r9b",
			"r10h", "r10b",
			"r11h", "r11b",
			"r12h", "r12b",
			"r13h", "r13b",
			"r14h", "r14b",
			"r15h", "r15b"
		];
		public static readonly string[] _16Bit =
		[
			"ax", "bx", "cx", "dx",
			"si", "di", "bp", "sp",
			"r8w", "r9w", "r10w", "r11w", "r12w", "r13w", "r14w", "r15w"
		];
		public static readonly string[] _32Bit =
		[
			"eax", "ebx", "ecx", "edx",
			"esi", "edi", "ebp", "esp",
			"r8d", "r9d", "r10d", "r11d", "r12d", "r13d", "r14d", "r15d"
		];
		public static readonly string[] _64Bit =
		[
			"rax", "rbx", "rcx", "rdx",
			"rsi", "rdi", "rbp", "rsp",
			"r8", "r9", "r10", "r11", "r12", "r13", "r14", "r15"
		];

		/// <summary>
		/// gets wheather a given string is a valid register name or not
		/// </summary>
		/// <param name="str"></param>
		/// <returns></returns>
		public static bool IsRegister(string str)
		{
			return
				_64Bit.Contains(str) ||
				_32Bit.Contains(str) ||
				_16Bit.Contains(str) ||
				_8Bit.Contains(str);
		}

		/// <summary>
		/// gets wheather the given token type is a register type or not
		/// </summary>
		/// <param name="type"></param>
		/// <returns></returns>
		public static bool IsRegister(TokenType type)
		{
			return
				type == TokenType._64BitRegister ||
				type == TokenType._32BitRegister ||
				type == TokenType._16BitRegister ||
				type == TokenType._8BitRegister;
		}

		/// <summary>
		/// gets wheather a token is a register or not using its type
		/// </summary>
		/// <param name="register"></param>
		/// <returns></returns>
		public static bool IsRegister(Token register)
		{
			return IsRegister(register.type);
		}

		/// <summary>
		/// gets the size of a given token in bytes using its type.
		/// Token type must be a register type
		/// </summary>
		/// <param name="register"></param>
		/// <returns></returns>
		/// <exception cref="Exception">Error: Token is not a register type</exception>
		public static int NumBytes(Token register)
		{
			return NumBits(register) / 8;
		}

		/// <summary>
		/// gets the size of a given token in bits using its type.
		/// Token type must be a register type
		/// </summary>
		/// <param name="reg"></param>
		/// <returns></returns>
		/// <exception cref="Exception">Error: Token is not a register type</exception>
		public static int NumBits(Token reg)
		{
			return reg.type switch
			{
				TokenType._8BitRegister => 8,
				TokenType._16BitRegister => 16,
				TokenType._32BitRegister => 32,
				TokenType._64BitRegister => 64,
				_ => throw new Exception("Error: Token is not a register type")
			};
		}
		public static int NumBits(string reg)
		{
			return
				_64Bit.Contains(reg) ? 64 :
				_32Bit.Contains(reg) ? 32 :
				_16Bit.Contains(reg) ? 16 :
				_8Bit.Contains(reg) ? 8 :
				throw new Exception("Error: Unknown register");
		}

		public static RegisterSizes Size(string reg)
		{
			return NumBits(reg) switch
			{
				64 => RegisterSizes._64,
				32 => RegisterSizes._32,
				16 => RegisterSizes._16,
				8 => RegisterSizes._8,
				_ =>throw new Exception("Error: Unknown register")
			};
		}

		/// <summary>
		/// converts a given register name to its corresponding tokenType
		/// </summary>
		/// <param name="reg"></param>
		/// <returns></returns>
		/// <exception cref="Exception">Error: Unknown register</exception>
		public static TokenType RegisterToType(string reg)
		{
			return
				_64Bit.Contains(reg) ? TokenType._64BitRegister :
				_32Bit.Contains(reg) ? TokenType._32BitRegister :
				_16Bit.Contains(reg) ? TokenType._16BitRegister :
				_8Bit .Contains(reg) ? TokenType._8BitRegister :
				int.TryParse(reg, out int _) ? TokenType.IntLit :		// Don't need the number from the parse, only the successfullness of the operation
				throw new Exception("Error: Unknown register");
		}

		public static TokenType RegisterToType(string reg, TokenType defaultType)
		{
			return
				_64Bit.Contains(reg) ? TokenType._64BitRegister :
				_32Bit.Contains(reg) ? TokenType._32BitRegister :
				_16Bit.Contains(reg) ? TokenType._16BitRegister :
				_8Bit.Contains(reg) ? TokenType._8BitRegister :
				int.TryParse(reg, out int _) ? TokenType.IntLit :		// Don't need the number from the parse, only the successfullness of the operation
				defaultType;
		}

		/// <summary>
		/// Get the token type for a register token
		/// </summary>
		/// <param name="reg"></param>
		/// <returns></returns>
		/// <exception cref="Exception"></exception>
		public static TokenType RegisterToType(Token reg)
		{
			return
				_64Bit.Contains(reg.value) ? TokenType._64BitRegister :
				_32Bit.Contains(reg.value) ? TokenType._32BitRegister :
				_16Bit.Contains(reg.value) ? TokenType._16BitRegister :
				_8Bit.Contains(reg.value) ? TokenType._8BitRegister :
				throw new Exception($"Error at {reg.line}:{reg.column}: Invalid register {reg.value}");
		}
		public static TokenType RegisterToType(Token reg, TokenType defaultType)
		{
			return
				_64Bit.Contains(reg.value) ? TokenType._64BitRegister :
				_32Bit.Contains(reg.value) ? TokenType._32BitRegister :
				_16Bit.Contains(reg.value) ? TokenType._16BitRegister :
				_8Bit.Contains(reg.value) ? TokenType._8BitRegister :
				defaultType;
		}

		/// <summary>
		/// Converts a register from one bit count to another
		/// </summary>
		/// <param name="reg"></param>
		/// <param name="convertTo"></param>
		/// <returns></returns>
		/// <exception cref="Exception">Invalid Register Size</exception>
		public static string ConvertRegisterSize(string reg, RegisterSizes convertTo)
		{
			string[] fromArr = NumBits(reg) switch
			{
				8 => _8Bit,
				16 => _16Bit,
				32 => _32Bit,
				64 => _64Bit,
				_ => throw new Exception("Error: Invalid From Register Size")
			};

			string[] toArr = convertTo switch
			{
				RegisterSizes._8 => _8Bit,
				RegisterSizes._16 => _16Bit,
				RegisterSizes._32 => _32Bit,
				RegisterSizes._64 => _64Bit,
				_ => throw new Exception("Error: Invalid To Register Size")
			};

			return toArr[Array.IndexOf(fromArr, reg)];
		}

		/// <summary>
		/// Converts between registers of the same size
		/// </summary>
		/// <param name="reg"></param>
		/// <param name="_64BitReg"></param>
		/// <returns></returns>
		public static string ConvertRegister(string reg, string _64BitReg)
		{
			string[] sizeArr = NumBits(reg) switch
			{
				8 => _8Bit,
				16 => _16Bit,
				32 => _32Bit,
				64 => _64Bit,
				_ => throw new Exception("Error: Invalid From Register Size")
			};

			int toIndex = Array.IndexOf(_64Bit, _64BitReg);
			return sizeArr[toIndex];
		}
	}

}
