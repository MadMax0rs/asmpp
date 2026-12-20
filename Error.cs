using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Schema;

namespace asmpp
{
	public enum ErrorSeverity : int
	{
		Message,
		Warning,
		Error
	}
	internal class Error
	{
		readonly string Message;
		readonly ErrorSeverity Severity;
		readonly string FileName;

		readonly int Column;
		readonly int Line;

		public Error(string message, ErrorSeverity severity, string fileName, Token token)
		{
			Message = message;
			Severity = severity;
			FileName = fileName;
			Column = token.column;
			Line = token.line;
		}

		public Error(string message, ErrorSeverity severity, string fileName, int column = 0, int line = 0)
		{
			Message = message;
			Severity = severity;
			FileName = fileName;
			Column = column;
			Line = line;
		}

		public Exception AsException()
		{
			return new Exception($"{FileName}:{Line}:{Column}: {Severity}: {Message}");
		}
	}
}
