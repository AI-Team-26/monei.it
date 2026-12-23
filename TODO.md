# TODO

## Backlog

- Feature 35 - Note for new entry must be a text are, large and multiline (4 lines visible)
- Bug 34 - The grid srollbar just appear a millisecond and disapper
- Bug 31 - "Save" for the new entry fails
    Microsoft.EntityFrameworkCore.DbUpdateException: An error occurred while saving the entity changes. See the inner exception for details.
    ---> Microsoft.Data.SqlClient.SqlException (0x80131904): The INSERT statement conflicted with the FOREIGN KEY constraint "FK_Registry_Account". The conflict occurred in database "monei", table "dbo.Account", column 'Id'.
    at Microsoft.Data.SqlClient.SqlConnection.OnError(SqlException exception, Boolean breakConnection, Action`1 wrapCloseInAction)
    at Microsoft.Data.SqlClient.SqlInternalConnection.OnError(SqlException exception, Boolean breakConnection, Action`1 wrapCloseInAction)
    at Microsoft.Data.SqlClient.TdsParser.ThrowExceptionAndWarning(TdsParserStateObject stateObj, SqlCommand command, Boolean callerHasConnectionLock, Boolean asyncClose)
    at Microsoft.Data.SqlClient.TdsParser.TryRun(RunBehavior runBehavior, SqlCommand cmdHandler, SqlDataReader dataStream, BulkCopySimpleResultSet bulkCopyHandler, TdsParserStateObject stateObj, Boolean& dataReady)
    at Microsoft.Data.SqlClient.SqlDataReader.TryHasMoreRows(Boolean& moreRows)
    at Microsoft.Data.SqlClient.SqlDataReader.TryReadInternal(Boolean setTimeout, Boolean& more)
    at Microsoft.Data.SqlClient.SqlDataReader.ReadAsyncExecute(Task task, Object state)
    at Microsoft.Data.SqlClient.SqlDataReader.InvokeAsyncCall[T](SqlDataReaderBaseAsyncCallContext`1 context)
    --- End of stack trace from previous location ---
    at Microsoft.EntityFrameworkCore.Update.AffectedCountModificationCommandBatch.ConsumeResultSetAsync(Int32 startCommandIndex, RelationalDataReader reader, CancellationToken cancellationToken)
    ClientConnectionId:ece486f6-eff9-4958-a23d-e6fa46a80e67
    Error Number:547,State:0,Class:16
    --- End of inner exception stack trace ---
    at Microsoft.EntityFrameworkCore.Update.AffectedCountModificationCommandBatch.ConsumeResultSetAsync(Int32 startCommandIndex, RelationalDataReader reader, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.Update.AffectedCountModificationCommandBatch.ConsumeAsync(RelationalDataReader reader, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.Update.ReaderModificationCommandBatch.ExecuteAsync(IRelationalConnection connection, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.Update.ReaderModificationCommandBatch.ExecuteAsync(IRelationalConnection connection, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.SqlServer.Update.Internal.SqlServerModificationCommandBatch.ExecuteAsync(IRelationalConnection connection, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.Update.Internal.BatchExecutor.ExecuteAsync(IEnumerable`1 commandBatches, IRelationalConnection connection, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.Update.Internal.BatchExecutor.ExecuteAsync(IEnumerable`1 commandBatches, IRelationalConnection connection, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.Update.Internal.BatchExecutor.ExecuteAsync(IEnumerable`1 commandBatches, IRelationalConnection connection, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.Storage.RelationalDatabase.SaveChangesAsync(IList`1 entries, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.ChangeTracking.Internal.StateManager.SaveChangesAsync(IList`1 entriesToSave, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.ChangeTracking.Internal.StateManager.SaveChangesAsync(StateManager stateManager, Boolean acceptAllChangesOnSuccess, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.SqlServer.Storage.Internal.SqlServerExecutionStrategy.ExecuteAsync[TState,TResult](TState state, Func`4 operation, Func`4 verifySucceeded, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.DbContext.SaveChangesAsync(Boolean acceptAllChangesOnSuccess, CancellationToken cancellationToken)
    at Microsoft.EntityFrameworkCore.DbContext.SaveChangesAsync(Boolean acceptAllChangesOnSuccess, CancellationToken cancellationToken)
    at Monei.Core.Repositories.RepositoryBase`2.CreateAsync(TEntity entity, CancellationToken cancellationToken) in D:\Programming\PROJECTS\monei.it\src\Monei.Core\Repositories\RepositoryBase.cs:line 37
    at Monei.Core.Repositories.RepositoryBase`2.CreateAsync(TEntity entity, CancellationToken cancellationToken) in D:\Programming\PROJECTS\monei.it\src\Monei.Core\Repositories\RepositoryBase.cs:line 38
    at Monei.Desktop.MainWindowViewModel.SaveEntryAsync() in D:\Programming\PROJECTS\monei.it\src\Monei.Desktop\MainWindowViewModel.cs:line 190

- Feature 23 [feat/23_registry_add_edit] Modal Create/Update window for registry entries, opening on click of a grid row: create and update through `RegistryEntryRepository`, with category/subcategory selection and basic validation (amount, date, operation type); delete lives in the same form. Operations are immediate and the grid refreshes with the same search afterwards.
- Feature 27 [feat/27_info_panel] Replace the status bar with a prominent information/error panel or modal dialog so load failures (for example database errors) are easy to see and act on.
- Feature 28 [feat/28_window_icon] Add the Monei logo/icon to the main window and application executable.
- Feature 24 [paused] [docs/24_login_requirements] Write down the decisions needed before Feature 21: how a flagged user enters with no stored password, minimum password rules, who saves the new password, and how verification runs off the UI thread. No code yet.
- Bug 20 [paused] [fix/20_user_passwords] When the User entity lands, store its password hashed like Account.Password (Argon2id PHC string)
- Feature 21 [paused] [feat/21_password_reset_flow] Login-time password reset flow using Account.PasswordResetRequired: force a new password when it is 1, clear it after the user sets one.
  Run VerifyPassword off the UI thread (~1 s per hash at current parameters) and add minimum password rules.

## Done
- Feature 30 [feat/30_testcontainers] TestContainers.MsSql starts fresh SQL Server per test fixture; schema created via EnsureCreated(); removed MONEI_TEST_SQL_CONNECTION_STRING dependency.
- Feature 33 [feat/33_local_error_diagnostics] Rolling error logs under %LocalAppData%\Monei\logs (one file per day, 1 MB cap, keep three), a modal dialog with the full exception plus Copy/Open-folder on Load/Save failures, and logging of unhandled crashes.
- Feature 29 [feat/29_predefined_ranges] Quick-range buttons under the date pickers (Current month, Current year, Previous year, Last year, Last 5 years); each sets the dates and reloads. Ranges come from `DateRange.For`.
- Feature 26 [feat/26_repository_base] `RepositoryBase<TEntity, TKey>` holds the shared CRUD operations; `CategoryRepository`, `SubcategoryRepository` and `RegistryEntryRepository` are thin subclasses.
- Feature 25 [feat/25_dbcontext_factory] Replaced the transient `MoneiDbContext` registration with `AddDbContextFactory`; each repository method now creates and disposes a fresh context through `IDbContextFactory<MoneiDbContext>`.
- Feature 22 [feat/22_registry_list] First real screen: date-range list in MainWindow via `GetByDateRangeAsync`, showing date, amount, operation type, category and note.
- Feature 13 [feat/13_remove_mongodb] Removed the last MongoDB leftover: the `MongoDB.Driver` version entry (`.gitignore` was already clean).
- Feature 12 [feat/12_desktop_sql_wiring] Desktop app wired to SQL Server via `appsettings.json`; `MongoRepository` and `MongoDbSettings` deleted.
- Bug 16 [fix/16_plaintext_passwords] `Account.Password` now hashed with Argon2id (self-describing PHC string, random salt). Migration path: SQL script widens column to nvarchar(128), blanks old plain text, marks rows for password reset.
- Bug 17 [fix/17_ef_smoke_test] Integration tests for the EF model (schema check against the real `Registry` table) and `GetByDateRangeAsync`, against the local SQL Server.
