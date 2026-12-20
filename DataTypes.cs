using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using asmpp;

namespace asmpp
{
	public enum SectionType
	{
		None,
		Data, // .data
		Vars, // .bss
		Prgm, // .text
		Label
	}
	public enum CommandLineOptions : uint
	{
		ShowStacktrace = 0b_0001,
		EntryPointDefined = 0b_0010,
		x64 = 0b_0100
	}
	public enum TokenType : int
	{
		/// <summary>
		/// Default if can't find a valid type
		/// </summary>
		None,
		/// <summary>
		/// External function definition
		/// </summary>
		Extern,
		/// <summary>
		/// Return
		/// </summary>
		Return,
		/// <summary>
		/// Section Keyword
		/// </summary>
		Section,
		/// <summary>
		/// Name of Section
		/// </summary>
		SectionLabel,
		/// <summary>
		/// Integer literal
		/// </summary>
		IntLit,
		/// <summary>
		/// Name of the function being called
		/// </summary>
		FuncCall,
		/// <summary>
		/// Function Definition
		/// </summary>
		Label,
		/// <summary>
		/// allows defining of global labels
		/// </summary>
		Global,
		/// <summary>
		/// String literal
		/// </summary>
		StrLit,
		/// <summary>
		/// ¯\_(ツ)_/¯ (unused)
		/// </summary>
		Set,
		/// <summary>
		/// (
		/// </summary>
		LParen,
		/// <summary>
		/// )
		/// </summary>
		RParen,
		/// <summary>
		/// {
		/// </summary>
		LBrace,
		/// <summary>
		/// }
		/// </summary>
		RBrace,
		/// <summary>
		/// [
		/// </summary>
		LBrack,
		/// <summary>
		/// ]
		/// </summary>
		RBrack,
		/// <summary>
		/// Arguments when calling a function
		/// </summary>
		Arg,
		/// <summary>
		/// Semicolon(;)
		/// </summary>
		Semi,
		/// <summary>
		/// Default for unhandled keyword
		/// </summary>
		Keyword,
		/// <summary>
		/// The name of a variable or register
		/// </summary>
		Name,
		/// <summary>
		/// Chars that hold no real purpose for the final compilation, but could still cause errors if used incorrectly
		/// </summary>
		IgnoreChar,
		/// <summary>
		/// =, +=, -=, *=, /=, &=, |=, ^=, ++, --, <<, >>
		/// </summary>
		Operator,  // TODO: Implement &=, |=, ^=, ++, --, <<, >>, !
		/// <summary>
		/// al, ah, bl, ah, etc.
		/// </summary>
		_8BitRegister,
		/// <summary>
		/// ax, bx, cx, dx, etc.
		/// </summary>
		_16BitRegister,
		/// <summary>
		/// eax, ebx, ecx, edx, etc.
		/// </summary>
		_32BitRegister,
		/// <summary>
		/// rax, rbx, rcx, rdx, etc.
		/// </summary>
		_64BitRegister,
		/// <summary>
		/// byte, word, dword, qword, etc.
		/// </summary>
		SizeType,
		/// <summary>
		/// an address for a location in memory, but not the memory at the address
		/// </summary>
		MemoryAddress,
		/// <summary>
		/// the memory at a specified location
		/// </summary>
		MemoryReference,
		EndOfFile
		// TODO: Implement Comments
	}


	public struct Register(string name, int size)
	{
		public string name = name;

		/// <summary>
		/// The register can be addressed by the name or the nickname
		/// </summary>
		public string nickname = name;

		/// <summary>
		/// Register size in bits
		/// </summary>
		public int size = size;
	}
	public struct Var(string name, uint sizeBytes, uint size, string unit, string sizeType = "")
	{
		/// <summary>
		/// name of the variable
		/// </summary>
		public string name = name;
		/// <summary>
		/// defined size in bytes
		/// </summary>
		public uint sizeBytes = sizeBytes;
		/// <summary>
		/// defined size in unit is was defined with
		/// </summary>
		public uint size = size;
		/// <summary>
		/// Used when value is a memory reference, otherwise its null
		/// </summary>
		public string sizeType = sizeType;
		/// <summary>
		/// unit used to define var size
		/// </summary>
		public string unit = unit;
	}
	public struct Token(TokenType _type = TokenType.None, string _value = "", string _sizeType = "", uint? _size = null, int _column = 0, int _columnEnd = 0, int _line = 0)
	{
		public TokenType type = _type;
		/// <summary>
		/// string of what is typed in asmpp
		/// </summary>
		public string value = _value;
		/// <summary>
		/// byte, word, dword, etc.
		/// Used when value is a memory reference, otherwise its null
		/// </summary>
		public string sizeType = _sizeType;
		/// <summary>
		/// if applicable, the size in bytes(memory location, register, etc.)
		/// </summary>
		public uint? size = _size;
		/// <summary>
		/// if applicable, the size in bits(memory location, register, etc.)
		/// </summary>
		public uint? sizeBits;
		/// <summary>
		/// how many characters after the start of the line is this token's first character
		/// </summary>
		public int column = _column;
		/// <summary>
		/// how many characters after the start of the line is this token's last character
		/// </summary>
		public int columnEnd = _columnEnd;
		/// <summary>
		/// the line # in the asmpp document
		/// </summary>
		public int line = _line;

		/// <summary>
		/// calculates the size of the token in bytes
		/// </summary>
		/// <returns></returns>
		public readonly uint CalcSizeBytes()
		{
			return (uint)Math.Ceiling(CalcSizeBits() / 8f);
		}

		/// <summary>
		/// calculates the sie of the token in bits
		/// </summary>
		/// <returns></returns>
		public readonly int CalcSizeBits()
		{
			if (type == TokenType.MemoryAddress)
			{
				return (Program.selectedCommandLineOptions & (uint)CommandLineOptions.x64) == 0 ? 32 : 64;
			}

			if (type == TokenType.IntLit)
			{
				return (int)Math.Ceiling(Functions.NumBitsForInt(uint.Parse(value)) / 8f);
			}

			if (type == TokenType.MemoryReference)
			{
				return Consts.NumBytes(sizeType, 1);
			}

			try
			{
				return Registers.NumBits(this);
			}
			catch
			{
				return -1;
			}

		}
	}
}
