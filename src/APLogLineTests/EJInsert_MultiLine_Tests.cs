using Contract;
using LogFileHandler;
using LogLineHandler;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Samples;

namespace APLogLineTests
{
   /// <summary>
   /// NHSWS-19435: multi-line EJ receipt images (PRINTCASH_ATMRESTART, PRINT CASH) were split
   /// by ReadLine at body lines starting with '[' and then failed to parse in EJInsert.
   /// </summary>
   [TestClass]
   public class EJInsert_MultiLine_Tests
   {
      private static ILogFileHandler OpenSample(string sample)
      {
         ILogFileHandler logFileHandler = new APLogHandler(new CreateTextStreamReaderMock(), ParseType.AP, APLine.Factory);
         // real APLogs use CRLF
         logFileHandler.OpenLogFile(sample.Replace("\r\n", "\n").Replace("\n", "\r\n"));
         return logFileHandler;
      }

      [TestMethod]
      public void ReadLine_KeepsBracketBodyLineInsideEJInsert()
      {
         ILogFileHandler logFileHandler = OpenSample(samples_ejinsert.EJINSERT_PRINTCASH_ATMRESTART);

         string line1 = logFileHandler.ReadLine();
         Assert.IsTrue(line1.Contains("[TOTAL AMOUNT]"));
         Assert.IsTrue(line1.Contains("* UNKNOWN/RETRACT NOTE IS NOT INCLUDED"));
         Assert.IsTrue(line1.TrimEnd().EndsWith("')"));

         string line2 = logFileHandler.ReadLine();
         Assert.IsTrue(line2.Contains("MDB Path"));

         string line3 = logFileHandler.ReadLine();
         Assert.IsTrue(line3.Contains("Rows Affected: 1"));
         Assert.IsTrue(logFileHandler.EOF());
      }

      [TestMethod]
      public void ReadLine_KeepsBracketFirstBodyLineInsideEJInsert()
      {
         ILogFileHandler logFileHandler = OpenSample(samples_ejinsert.EJINSERT_PRINTCASH_CASHIN);

         string line1 = logFileHandler.ReadLine();
         Assert.IsTrue(line1.Contains("[CASHIN COUNT INFO]"));
         Assert.IsTrue(line1.Contains("LAST CLEARED : 10/02/2026 10:14:09"));

         string line2 = logFileHandler.ReadLine();
         Assert.IsTrue(line2.Contains("MDB Path"));
         Assert.IsTrue(logFileHandler.EOF());
      }

      [TestMethod]
      public void ReadLine_LegacyFormatStillSplitsOnTimestamp()
      {
         ILogFileHandler logFileHandler = OpenSample(samples_ejinsert.EJINSERT_LEGACY_TWO_LINES);

         string line1 = logFileHandler.ReadLine();
         Assert.IsTrue(line1.StartsWith("[2023-07-29 00:00:10-785]"));
         Assert.IsFalse(line1.Contains("Rows Affected"));

         string line2 = logFileHandler.ReadLine();
         Assert.IsTrue(line2.StartsWith("[2023-07-29 00:00:10-790]"));
         Assert.IsTrue(logFileHandler.EOF());
      }

      [TestMethod]
      public void EJInsert_ParsesPrintCashAtmRestart()
      {
         ILogFileHandler logFileHandler = OpenSample(samples_ejinsert.EJINSERT_PRINTCASH_ATMRESTART);
         ILogLine logLine = logFileHandler.IdentifyLine(logFileHandler.ReadLine());
         Assert.IsTrue(logLine is EJInsert);

         EJInsert apLine = (EJInsert)logLine;
         Assert.AreEqual(APLogType.EJInsert, apLine.apType);
         Assert.AreEqual("2026-10-02 03:03:03.388", apLine.Timestamp);
         Assert.AreEqual("ejournal", apLine.ejTable);

         Assert.AreEqual(3, apLine.ejColumns.Length);
         Assert.AreEqual("MachineNO", apLine.ejColumns[0]);
         Assert.AreEqual("Code", apLine.ejColumns[1]);
         Assert.AreEqual("EvtDescription", apLine.ejColumns[2]);

         // the comma in '2,000 USD' must not split the value
         Assert.AreEqual(3, apLine.ejValues.Length);
         Assert.AreEqual("DD**0635", apLine.ejValues[0]);
         Assert.AreEqual("2", apLine.ejValues[1]);
         Assert.IsTrue(apLine.ejValues[2].StartsWith("PRINTCASH_ATMRESTART :\nCASH COUNT INFO\n"));
         Assert.IsTrue(apLine.ejValues[2].Contains("[TOTAL AMOUNT]\nINIT AMOUNT:              2,000 USD"));
         Assert.IsTrue(apLine.ejValues[2].EndsWith("* UNKNOWN/RETRACT NOTE IS NOT INCLUDED"));
         Assert.IsFalse(apLine.ejValues[2].Contains("\r"));
      }

      [TestMethod]
      public void EJInsert_ParsesPrintCashCashIn()
      {
         ILogFileHandler logFileHandler = OpenSample(samples_ejinsert.EJINSERT_PRINTCASH_CASHIN);
         ILogLine logLine = logFileHandler.IdentifyLine(logFileHandler.ReadLine());
         Assert.IsTrue(logLine is EJInsert);

         EJInsert apLine = (EJInsert)logLine;
         Assert.AreEqual("ejournal", apLine.ejTable);
         Assert.AreEqual(3, apLine.ejValues.Length);
         Assert.IsTrue(apLine.ejValues[2].StartsWith("PRINT CASH: \n[CASHIN COUNT INFO]\nMACHINE :DD**0635"));
         Assert.IsTrue(apLine.ejValues[2].EndsWith("LAST CLEARED : 10/02/2026 10:14:09"));
      }

      [TestMethod]
      public void EJInsert_IgnoresBracketsAndEscapedQuotesInsideLiterals()
      {
         string sample =
            "  INFO [2026-10-02 11:31:30-499] [v02.02.09.02] [MDBJournalWriter.ExecuteQuery] [TID:1] " +
            "INSERT INTO ejournal(MachineNO,Code,EvtDescription) VALUES ('DD**0635','2','PRINT THIS PAGE(DISPLAY CASH O''S, (unbalanced')";

         ILogFileHandler logFileHandler = new APLogHandler(new CreateTextStreamReaderMock(), ParseType.AP, APLine.Factory);
         EJInsert apLine = (EJInsert)logFileHandler.IdentifyLine(sample);

         Assert.AreEqual("ejournal", apLine.ejTable);
         Assert.AreEqual(3, apLine.ejValues.Length);
         Assert.AreEqual("PRINT THIS PAGE(DISPLAY CASH O'S, (unbalanced", apLine.ejValues[2]);
      }
   }
}
