using System;
using System.Text;
using Contract;
using LogLineHandler;

namespace LogFileHandler
{
   /// <summary>
   /// Reads application logs 
   /// </summary>
   public class APLogHandler : LogHandler, ILogFileHandler
   {

      public APLogHandler(ICreateStreamReader createReader, ParseType parseType = ParseType.AP, Func<ILogFileHandler, string, ILogLine> Factory = null) : base(parseType, createReader, Factory)
      {
         LogExpression = "APLog*.*";
         Name = "APLogFileHandler";
      }

      /// <summary>
      /// EOF test
      /// </summary>
      /// <returns>true if read to EOF; false otherwise</returns>
      public bool EOF()
      {
         return traceFilePos >= logFile.Length;
      }

      /// <summary>
      /// Read one log line from a twlog file. 
      /// </summary>
      /// <returns></returns>
      public string ReadLine()
      {
         // builder will hold the line
         StringBuilder builder = new StringBuilder();

         bool endOfLine = false;

         // while not EOL or EOF
         while (!endOfLine && !EOF())
         {
            char c = ' ';
            try
            {
               c = logFile[traceFilePos];
            }
            catch (Exception e)
            {
               this.ctx.ConsoleWriteLogLine(String.Format("Exception {0} - traceFilePos = {1} logFile.Length = {2}", e.Message, traceFilePos, logFile.Length));
            }
            if (c < 128)
            {
               builder.Append(c);

               // generally, '\n' means EOL
               if (c.Equals('\n'))
               {
                  try
                  {
                     // OLD format: the next line starts with a timestamp, e.g. '[2023-04-29 13:17:31-169][3]...'
                     // Require '[' followed by a 4-digit year and '-', not just '[': multi-line payloads
                     // (EJ receipt images) contain body lines such as '[TOTAL AMOUNT]' or
                     // '[CASHIN COUNT INFO]' that must stay part of the current log line.
                     endOfLine = IsLegacyTimestampStart(traceFilePos + 1);

                     if (!endOfLine)
                     {
                        // NEW: look for '  INFO [' or '  WARN [' or ' ERROR ['
                        char c1 = logFile[traceFilePos + 1];
                        char c2 = logFile[traceFilePos + 2];
                        char c3 = logFile[traceFilePos + 3];
                        char c4 = logFile[traceFilePos + 4];
                        char c5 = logFile[traceFilePos + 5];
                        char c6 = logFile[traceFilePos + 6];
                        char c7 = logFile[traceFilePos + 7];
                        char c8 = logFile[traceFilePos + 8];

                        endOfLine =
                           (
                              ((c1 == ' ') && (c2 == ' ') && (c3 == 'I') && (c4 == 'N') && (c5 == 'F') && (c6 == 'O') && (c7 == ' ') && (c8 == '[')) ||
                              ((c1 == ' ') && (c2 == ' ') && (c3 == 'W') && (c4 == 'A') && (c5 == 'R') && (c6 == 'N') && (c7 == ' ') && (c8 == '[')) ||
                              ((c1 == ' ') && (c2 == 'E') && (c3 == 'R') && (c4 == 'R') && (c5 == 'O') && (c6 == 'R') && (c7 == ' ') && (c8 == '['))
                           );
                     }
                  }
                  catch (Exception)
                  {
                     endOfLine = true;
                  }
               }
            }
            traceFilePos++;
         }

         return builder.ToString();
      }

      /// <summary>
      /// True if a legacy-format log line ('[yyyy-') starts at pos.
      /// </summary>
      private bool IsLegacyTimestampStart(int pos)
      {
         if (pos + 5 >= logFile.Length)
         {
            return false;
         }

         return logFile[pos] == '[' &&
                char.IsDigit(logFile[pos + 1]) &&
                char.IsDigit(logFile[pos + 2]) &&
                char.IsDigit(logFile[pos + 3]) &&
                char.IsDigit(logFile[pos + 4]) &&
                logFile[pos + 5] == '-';
      }

      public ILogLine IdentifyLine(string logLine)
      {
            return Factory(this, logLine);
      }
   }
}
