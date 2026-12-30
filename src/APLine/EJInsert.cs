using RegEx;
using Contract;
using System;
using System.Collections.Generic;
using System.Text;

namespace LogLineHandler
{
   public class EJInsert : APLine
   {
      public string ejTable = string.Empty;
      public string[] ejColumns = null;
      public string[] ejValues = null;

      public EJInsert(ILogFileHandler parent, string logLine, APLogType apType = APLogType.EJInsert) : base(parent, logLine, apType)
      {
      }

      /// <summary>
      /// Return the outermost parenthesised terms in the input, without their brackets.
      /// Brackets inside single-quoted SQL string literals are ignored, so a value like
      /// 'TRANSACTION DATA (COMPLETED' or a multi-line receipt image cannot unbalance the scan.
      /// </summary>
      static List<string> ExtractOutermostTerms(string input)
      {
         List<string> terms = new List<string>();
         int depth = 0;
         int start = -1;
         bool inQuote = false;

         for (int i = 0; i < input.Length; i++)
         {
            char current = input[i];

            if (current == '\'')
            {
               // SQL escapes a quote inside a literal as two quotes ('')
               if (inQuote && i + 1 < input.Length && input[i + 1] == '\'')
               {
                  i++;
                  continue;
               }
               inQuote = !inQuote;
            }
            else if (inQuote)
            {
               continue;
            }
            else if (current == '(')
            {
               if (depth == 0)
               {
                  start = i; // Mark the start of an outermost term
               }
               depth++;
            }
            else if (current == ')' && depth > 0)
            {
               depth--;
               if (depth == 0) // End of an outermost term
               {
                  // Add the term without brackets
                  terms.Add(input.Substring(start + 1, i - start - 1));
               }
            }
         }

         return terms;
      }

      /// <summary>
      /// Split a comma-separated SQL list into its items. Commas inside single-quoted
      /// literals (e.g. 'INIT AMOUNT:  2,000 USD') do not split the item.
      /// </summary>
      static List<string> SplitSqlList(string input)
      {
         List<string> items = new List<string>();
         StringBuilder current = new StringBuilder();
         bool inQuote = false;

         for (int i = 0; i < input.Length; i++)
         {
            char c = input[i];

            if (c == '\'')
            {
               if (inQuote && i + 1 < input.Length && input[i + 1] == '\'')
               {
                  current.Append(c);
                  current.Append(c);
                  i++;
                  continue;
               }
               inQuote = !inQuote;
               current.Append(c);
            }
            else if (c == ',' && !inQuote)
            {
               items.Add(current.ToString());
               current.Clear();
            }
            else
            {
               current.Append(c);
            }
         }
         items.Add(current.ToString());

         return items;
      }

      /// <summary>
      /// Clean one column name or value: trim, strip the enclosing quotes, un-escape ''
      /// and normalise CRLF to LF so multi-line receipt text reads cleanly in Excel.
      /// </summary>
      static string CleanSqlItem(string item)
      {
         string s = item.Trim();
         if (s.Length >= 2 && s[0] == '\'' && s[s.Length - 1] == '\'')
         {
            s = s.Substring(1, s.Length - 2).Replace("''", "'");
         }
         else
         {
            s = s.Replace("'", "");
         }
         return s.Replace("\r\n", "\n").Replace("\r", "\n").Trim();
      }

      protected override void Initialize()
      {
         base.Initialize();

         int idx = logLine.IndexOf("INSERT INTO ");
         if (idx == -1)
         {
            return;
         }
         string subLogLine = string.Empty; 
         try
         {

            // e.g. INSERT INTO[Session] (ATMId, StartDate, IdentificationType) VALUES('NM000560','01/16/2024 16:58:24 PM','TellerIdentification')
            // e.g. INSERT INTO[Transaction] (ATMId, IdRelatedTx, SessionId, TellerId,[ATMDateTime], TransactionDateTime, TransactionType, AccountNumberMasked, AccountNumber, AccountType, AmountRequested, AmountDispensed, AmountDeposited, HostType, TotalCashAmount, TotalCheckAmount, TotalChecksDeposited, Success) VALUES('NM000560', 0, 1888, 'Jorge', '1/16/2024 4:58:24 PM', '1/16/2024 4:58:24 PM', 'CashDeposit', '7458', '9797458', 'Savings', 43, 0, 43, 'ActiveTeller', 43, 0, 0, True)
            // e.g. INSERT INTO ejournal(MachineNO, Code, EvtDescription) VALUES('NM000560', '2', '[Sensors]ProximityChanged -> PRESENT')
            // e.g. INSERT INTO ejournal(MachineNO,Code,EvtDescription) VALUES ('9410D203','2','TRANSACTION REQUESTING: OPcode[BA     A]')
            // e.g. INSERT INTO ejournal(MachineNO, Code, EvtDescription, OPCode, Track2, Amount, TranSerialNo, ReqCnt_A, ReqCnt_B, ReqCnt_C, ReqCnt_D, ReqCnt_E, ReqCnt_F, ReqCnt_G, Deno_1, Deno_2, Deno_3, Deno_4, DispCnt_1, DispCnt_2, DispCnt_3, DispCnt_4, RemCnt_1, RemCnt_2, RemCnt_3, RemCnt_4, PickCnt_1, PickCnt_2, PickCnt_3, PickCnt_4, RejCnt_1, RejCnt_2, RejCnt_3, RejCnt_4, Line_1, Line_4, Line_6, Line_7, Line_8, Line_9, Line_10, Line_13, Line_14, Line_16, Line_17, Line_19, Line_20) VALUES('9410D203', '1', 'TRANSACTION DATA (COMPLETED)', 'BA     A', '510639XXXXXX4256', '00060000', '8113', '00', '00', '00', '06', '0', '0', '0', 'A', 'B', 'C', 'D', '0', '0', '0', '6', '1897', '703', '808', '464', '0', '0', '0', '6', '0', '0', '0', '0', '09/29/24  18:05     9410D203', '************4256-0', '164-20 NORTHERN BLVD ', 'FLUSHING, NY', 'RECORD NO.              8113', 'WITHDRAWAL        $   600.00', 'FROM CHECKING', 'TOTAL            $   2430.98 ', 'AVAILABLE        $   2430.98 ', 'US Debit                        ', 'A0000000042203', '


            // process the log line to remove all redundant text
            subLogLine = logLine.Substring(idx);
            subLogLine = subLogLine.Replace("INSERT INTO", "");
            subLogLine = subLogLine.Replace("[Session] ", "Session ");
            subLogLine = subLogLine.Replace("[Transaction] ", "Transaction ");
            subLogLine = subLogLine.Replace("ejournal(", "ejournal (");

            idx = subLogLine.IndexOf("(");
            if (idx == -1)
            {
               return;
            }

            // Session, Transaction or ejournal
            ejTable = subLogLine.Substring(0, idx).Trim();
            subLogLine = subLogLine.Substring(idx).Trim();

            // Get rid of VALUES, leaving 2 terms - columns and values
            subLogLine = subLogLine.Replace("VALUES", "");

            // There are two terms - the columns term and the values term. Isolate both terms 
            List<String> terms = ExtractOutermostTerms(subLogLine);
            if (terms.Count != 2)
            {
               this.parentHandler.ctx.ConsoleWriteLogLine(String.Format("Failed to isolate two terms: {0}", subLogLine));
               ejTable = string.Empty;
               return;
            }

            List<string> columns = SplitSqlList(terms[0]);
            List<string> values = SplitSqlList(terms[1]);
            if (columns.Count != values.Count)
            {
               this.parentHandler.ctx.ConsoleWriteLogLine(String.Format("EJInsert column/value count mismatch ({0} vs {1}): {2}", columns.Count, values.Count, subLogLine));
               ejTable = string.Empty;
               return;
            }

            ejColumns = new string[columns.Count];
            ejValues = new string[values.Count];
            for (int i = 0; i < columns.Count; i++)
            {
               ejColumns[i] = CleanSqlItem(columns[i]);
               ejValues[i] = CleanSqlItem(values[i]);
            }
         }
         catch(Exception e)
         {
            parentHandler.ctx.ConsoleWriteLogLine(String.Format("EJInsert EXCEPTION Failed to parse : {0} : {1}", e.Message, subLogLine));
            ejTable = string.Empty;
            ejColumns = null;
            ejValues = null;
         }
      }
   }
}
