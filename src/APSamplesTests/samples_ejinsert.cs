namespace Samples
{
   public static class samples_ejinsert
   {
      public const string EJINSERT_1 =
@"[2023-07-29 00:00:10-785][3][][MDBJournalWriter    ][ExecuteQuery        ][NORMAL]INSERT INTO [Session] (ATMId,StartDate,IdentificationType,IdentificationNumberMasked,IdentificationNumber,AuthenticationType) VALUES ('57261009','07/29/2023 00:00:10 AM','BankCard','5247','5537340003345247','PIN')";

      public const string EJINSERT_2 =
@"[2023-07-29 08:38:53-725][3][][MDBJournalWriter    ][ExecuteQuery        ][NORMAL]INSERT INTO [Transaction] (ATMId,IdRelatedTx,SessionId,[ATMDateTime],TransactionDateTime,TransactionType,SequenceNumber,AccountNumber,AmountRequested,AmountDispensed,AmountDeposited,HostType,TotalCashAmount,TotalCheckAmount,TotalChecksDeposited,Success) VALUES ('57261009',0,601,'7/29/2023 8:38:53 AM','7/29/2023 8:38:53 AM','PinAuthentication','2648','007',0,0,0,'NDC',0,0,0,True)";

      public const string EJINSERT_3 =
@"[2023-09-12 07:30:39-094][3][][MDBJournalWriter    ][ExecuteQuery        ][NORMAL]INSERT INTO [Session] (ATMId,StartDate,IdentificationType,IdentificationNumberMasked,AuthenticationType) VALUES ('T2790017','09/12/2023 07:30:39 AM','BankCard','0029','PIN')";

      public const string EJINSERT_4 =
@"[2023-09-12 07:30:39-109][3][][MDBJournalWriter    ][ExecuteQuery        ][NORMAL]INSERT INTO [Transaction] (ATMId,IdRelatedTx,SessionId,[ATMDateTime],TransactionDateTime,TransactionType,SequenceNumber,AccountNumberMasked,AccountType,AmountRequested,AmountDispensed,AmountDeposited,HostType,TotalCashAmount,TotalCheckAmount,TotalChecksDeposited,Success) VALUES ('T2790017',0,810,'9/12/2023 7:30:38 AM','9/12/2023 7:30:38 AM','CheckDeposit','7087','3159','Checking',230.03,0,230.03,'NDC',0,230.03,1,True)";
      // NHSWS-19435: multi-line EJ receipt image whose body contains a line starting with '['
      // ('[TOTAL AMOUNT]') and a value with a comma inside the quoted literal ('2,000 USD').
      // Followed by two ordinary log lines so ReadLine boundaries can be tested.
      public const string EJINSERT_PRINTCASH_ATMRESTART =
@"  INFO [2026-10-02 03:03:03-388] [v02.02.09.02] [MDBJournalWriter.ExecuteQuery] [TID:5] INSERT INTO ejournal(MachineNO,Code,EvtDescription) VALUES ('DD**0635','2','PRINTCASH_ATMRESTART :
CASH COUNT INFO
MACHINE :DD**0635
DATE    :10/02/2026
TIME    :03:03:03
    CUR DENO INIT-DISP+STOR= CST+ REJ

MIX CASSETTE COUNT      : *0000
RETRACT CASSETTE COUNT  : *0000

[TOTAL AMOUNT]
INIT AMOUNT:              2,000 USD
DISP AMOUNT:                  0 USD
STOR AMOUNT:                  0 USD
REM  AMOUNT:              2,000 USD
* UNKNOWN/RETRACT NOTE IS NOT INCLUDED
')
  INFO [2026-10-02 03:03:03-388] [v02.02.09.02] [MDBJournalWriter.ExecuteQuery] [TID:5] MDB Path: D:\EJournal\ej.mdb
  INFO [2026-10-02 03:03:03-388] [v02.02.09.02] [MDBJournalWriter.ExecuteQuery] [TID:5] Rows Affected: 1
";

      // NHSWS-19435: multi-line EJ receipt image whose FIRST body line starts with '['.
      public const string EJINSERT_PRINTCASH_CASHIN =
@"  INFO [2026-10-02 11:07:20-932] [v02.02.09.02] [MDBJournalWriter.ExecuteQuery] [TID:10] INSERT INTO ejournal(MachineNO,Code,EvtDescription) VALUES ('DD**0635','2','PRINT CASH: 
[CASHIN COUNT INFO]
MACHINE :DD**0635
DATE    :10/02/2026
TIME    :11:07:19

 CST  NO  TYPE       COUNT
 CST  6   RETRACT        0

TOTAL AMOUNT: USD 0

NO   CUR    DENO   DEP + RET  =  TOT
01   USD  **0001     0     0   *0000
08  ----   ----      0     0   *0000

LAST CLEARED : 10/02/2026 10:14:09
')
  INFO [2026-10-02 11:07:20-932] [v02.02.09.02] [MDBJournalWriter.ExecuteQuery] [TID:10] MDB Path: D:\EJournal\ej.mdb
";

      // Legacy log format: every line starts with '[yyyy-'. ReadLine must still split these.
      public const string EJINSERT_LEGACY_TWO_LINES =
@"[2023-07-29 00:00:10-785][3][][MDBJournalWriter    ][ExecuteQuery        ][NORMAL]INSERT INTO [Session] (ATMId,StartDate,IdentificationType,IdentificationNumberMasked,AuthenticationType) VALUES ('57261009','07/29/2023 00:00:10 AM','BankCard','5247','PIN')
[2023-07-29 00:00:10-790][3][][MDBJournalWriter    ][ExecuteQuery        ][NORMAL]Rows Affected: 1
";
   }
}
