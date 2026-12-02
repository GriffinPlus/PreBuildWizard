///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the Griffin+ PreBuildWizard (https://github.com/griffinplus/PreBuildWizard).
//
// Copyright 2026 Sascha Falk <sascha@falk-online.eu>
//
// Licensed under the Apache License, Version 2.0 (the "License"); you may not use this file except in compliance
// with the License. You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software distributed under the License is distributed
// on an "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied. See the License for
// the specific language governing permissions and limitations under the License.
///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

using System.IO;
using System.Text;
using System.Xml;

namespace GriffinPlus.PreBuildWizard
{

	/// <summary>
	/// Determines the encoding of text files, so patched files can be written back without changing their encoding.
	/// </summary>
	internal static class TextFileEncoding
	{
		/// <summary>
		/// UTF-8 without byte order mark.
		/// Pass it as default encoding to <see cref="StreamReader"/> to keep files without byte order mark free of it when writing them back.
		/// </summary>
		/// <remarks>
		/// If a file has no byte order mark, <see cref="StreamReader.CurrentEncoding"/> returns the default encoding of the reader.
		/// Without an explicit default this is <see cref="Encoding.UTF8"/>, which emits a byte order mark when writing.
		/// </remarks>
		public static readonly Encoding Utf8WithoutBom = new UTF8Encoding(false);

		/// <summary>
		/// Determines the encoding of the specified text file by its byte order mark.
		/// </summary>
		/// <param name="path">Path of the file to examine.</param>
		/// <returns>
		/// The encoding indicated by the byte order mark of the file;
		/// <see cref="Utf8WithoutBom"/>, if the file does not start with a byte order mark.
		/// </returns>
		public static Encoding Detect(string path)
		{
			using var reader = new StreamReader(path, Utf8WithoutBom, true);
			reader.Peek(); // reads the first block, which detects the byte order mark
			return reader.CurrentEncoding;
		}

		/// <summary>
		/// Determines the encoding of the specified XML file.
		/// </summary>
		/// <param name="path">Path of the XML file to examine.</param>
		/// <param name="doc">The XML document loaded from the file.</param>
		/// <returns>
		/// The encoding indicated by the byte order mark of the file, if present;
		/// otherwise the encoding named in the XML declaration, if it is not UTF-8;
		/// otherwise <see cref="Utf8WithoutBom"/>.
		/// </returns>
		public static Encoding DetectXml(string path, XmlDocument doc)
		{
			Encoding encoding = Detect(path);
			if (encoding.GetPreamble().Length > 0) return encoding;

			// without byte order mark, the XML declaration names the encoding (UTF-8, if absent)
			string declaredEncodingName = (doc.FirstChild as XmlDeclaration)?.Encoding;
			if (string.IsNullOrEmpty(declaredEncodingName)) return encoding;
			Encoding declaredEncoding = Encoding.GetEncoding(declaredEncodingName);
			return declaredEncoding is UTF8Encoding ? encoding : declaredEncoding;
		}
	}

}
