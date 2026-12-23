# TODO

## Backlog

- Feature 33 [urgent] - Add a diagnostic system.
  1. Log exceptions to a local file
     - Example location: %LocalAppData%\Monei\logs\monei.log or near the .exe
     - File can be recreated on ecery start and size capped to 1 MB to avoid loop writes to make it grow indefinitely.
     - Log the full exception (ex.ToString()), including stack trace and inner exception.
     - Do not log private entry values such as amount or note.

  2. Show the real error to the user
     - Keep the status bar short.
     - When Save fails, open a modal error dialog containing the full exception text (expandable if too big).
       Show also a link to the log file position.
     - The user can copy that text from the dialog or the log file and send it back.

  3. Apply the same handling to Load failures, because the same problem exists there.

- Bug 32 - On an error the status bar shows "Failed to save... See inner exception for details."
  But there is no way to see the inner exception.
- Bug 31 - "Save" for the new entry fails
- Bug 30 - Status bar test cannot copied easily (is not possible to select it)
- Feature 23 [feat/23_registry_add_edit] Modal Create/Update window for registry entries, opening on click of a grid row: create and update through `RegistryEntryRepository`, with category/subcategory selection and basic validation (amount, date, operation type); delete lives in the same form. Operations are immediate and the grid refreshes with the same search afterwards.
- Feature 27 [feat/27_info_panel] Replace the status bar with a prominent information/error panel or modal dialog so load failures (for example database errors) are easy to see and act on.
- Feature 28 [feat/28_window_icon] Add the Monei logo/icon to the main window and application executable.
- Feature 30 [feat/30_testcontainers] Use `Testcontainers.MsSql` to start and dispose one temporary SQL Server container per integration-test fixture.
  Create the schema independently, remove the `MONEI_TEST_SQL_CONNECTION_STRING` dependency, and run the tests in the Ubuntu GitHub workflow.
- Feature 24 [paused] [docs/24_login_requirements] Write down the decisions needed before Feature 21: how a flagged user enters with no stored password, minimum password rules, who saves the new password, and how verification runs off the UI thread. No code yet.
- Bug 20 [fix/20_user_passwords] When the User entity lands, store its password hashed like Account.Password (Argon2id PHC string)
- Feature 21 [paused] [feat/21_password_reset_flow] Login-time password reset flow using Account.PasswordResetRequired: force a new password when it is 1, clear it after the user sets one.
  Run VerifyPassword off the UI thread (~1 s per hash at current parameters) and add minimum password rules.

## Done
- Feature 29 [feat/29_predefined_ranges] Quick-range buttons under the date pickers (Current month, Current year, Previous year, Last year, Last 5 years); each sets the dates and reloads. Ranges come from `DateRange.For`.
- Feature 26 [feat/26_repository_base] `RepositoryBase<TEntity, TKey>` holds the shared CRUD operations; `CategoryRepository`, `SubcategoryRepository` and `RegistryEntryRepository` are thin subclasses.
- Feature 25 [feat/25_dbcontext_factory] Replaced the transient `MoneiDbContext` registration with `AddDbContextFactory`; each repository method now creates and disposes a fresh context through `IDbContextFactory<MoneiDbContext>`.
- Feature 22 [feat/22_registry_list] First real screen: date-range list in MainWindow via `GetByDateRangeAsync`, showing date, amount, operation type, category and note.
- Feature 13 [feat/13_remove_mongodb] Removed the last MongoDB leftover: the `MongoDB.Driver` version entry (`.gitignore` was already clean).
- Feature 12 [feat/12_desktop_sql_wiring] Desktop app wired to SQL Server via `appsettings.json`; `MongoRepository` and `MongoDbSettings` deleted.
- Bug 16 [fix/16_plaintext_passwords] `Account.Password` now hashed with Argon2id (self-describing PHC string, random salt). Migration path: SQL script widens column to nvarchar(128), blanks old plain text, marks rows for password reset.
- Bug 17 [fix/17_ef_smoke_test] Integration tests for the EF model (schema check against the real `Registry` table) and `GetByDateRangeAsync`, against the local SQL Server.
