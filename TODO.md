# TODO

## Backlog
- Bug 20 [fix/20_user_passwords] When the User entity lands, store its password hashed like Account.Password (Argon2id PHC string)
- Feature 21 [feat/21_password_reset_flow] Login-time password reset flow using Account.PasswordResetRequired: force a new password when it is 1, clear it after the user sets one.
  Run VerifyPassword off the UI thread (~1 s per hash at current parameters) and add minimum password rules.
- Feature 23 [feat/23_registry_add_edit] Modal Create/Update window for registry entries, opening on click of a grid row: create and update through `RegistryEntryRepository`, with category/subcategory selection and basic validation (amount, date, operation type); delete lives in the same form. Operations are immediate and the grid refreshes with the same search afterwards.
- Feature 27 [feat/27_info_panel] Replace the status bar with a prominent information/error panel or modal dialog so load failures (for example database errors) are easy to see and act on.
- Feature 28 [feat/28_window_icon] Add the Monei logo/icon to the main window and application executable.
- Feature 30 [feat/30_testcontainers] Use `Testcontainers.MsSql` to start and dispose one temporary SQL Server container per integration-test fixture.
  Create the schema independently, remove the `MONEI_TEST_SQL_CONNECTION_STRING` dependency, and run the tests in the Ubuntu GitHub workflow.
- Docs 24 [docs/24_login_requirements] Write down the decisions needed before Feature 21: how a flagged user enters with no stored password, minimum password rules, who saves the new password, and how verification runs off the UI thread. No code yet.

## Done
- Feature 29 [feat/29_predefined_ranges] Quick-range buttons under the date pickers (Current month, Current year, Previous year, Last year, Last 5 years); each sets the dates and reloads. Ranges come from `DateRange.For`.
- Feature 26 [feat/26_repository_base] `RepositoryBase<TEntity, TKey>` holds the shared CRUD operations; `CategoryRepository`, `SubcategoryRepository` and `RegistryEntryRepository` are thin subclasses.
- Feature 25 [feat/25_dbcontext_factory] Replaced the transient `MoneiDbContext` registration with `AddDbContextFactory`; each repository method now creates and disposes a fresh context through `IDbContextFactory<MoneiDbContext>`.
- Feature 22 [feat/22_registry_list] First real screen: date-range list in MainWindow via `GetByDateRangeAsync`, showing date, amount, operation type, category and note.
- Feature 13 [feat/13_remove_mongodb] Removed the last MongoDB leftover: the `MongoDB.Driver` version entry (`.gitignore` was already clean).
- Feature 12 [feat/12_desktop_sql_wiring] Desktop app wired to SQL Server via `appsettings.json`; `MongoRepository` and `MongoDbSettings` deleted.
- Bug 16 [fix/16_plaintext_passwords] `Account.Password` now hashed with Argon2id (self-describing PHC string, random salt). Migration path: SQL script widens column to nvarchar(128), blanks old plain text, marks rows for password reset.
- Bug 17 [fix/17_ef_smoke_test] Integration tests for the EF model (schema check against the real `Registry` table) and `GetByDateRangeAsync`, against the local SQL Server.
- Bug 19 [fix/19_startupuri] `App.xaml` used `StartupUri`, which requires a default `MainWindow` constructor; the window is now created via DI in `OnStartup`.
- Bug 18 [fix/18_appxaml_bad_resource] `App.xaml` merged a nonexistent `CommunityToolkit.Mvvm` `Styles.xaml`, crashing the app at startup with a XamlParseException.
- Feature 11.1 [feat/11.1_ef_core_package] `Microsoft.EntityFrameworkCore.SqlServer` added to Core, with a pinned `System.Security.Cryptography.Pkcs` because `Microsoft.Data.SqlClient` pulls a vulnerable version.
- Feature 10 [docs/10_sql_server_decision] Database decision: SQL Server (the old site already uses it). README updated, MongoDB migration doc removed, replacement split into Features 11–12.
- Feature 8 [feat/08_github_workflow] Add GitHub workflow for Build and Test the app.
- Feature 3 [docs/03_db_backup] One-time migration dump doc (removed later: the old database is SQL Server, not MongoDB).
- Feature 1 [docs/01_desktop_tech] Decide the technology to use for the desktop app: WPF + .NET 10 LTS, CommunityToolkit.Mvvm, MongoDB.Driver, NUnit + Moq.
- Feature 2 [docs/02_db_location] Decide where to keep the database for the first release: local MongoDB 8 in Docker with a `./mongo-data` bind mount; README explains the desktop-first porting path to the dockerized web app + API for mobile.
- Feature 4 [feat/04_skeleton] Scaffold the solution: Core + NUnit tests + Docker MongoDB (WPF shell moved to Feature 5).
- Feature 5 [feat/05_wpf_shell] WPF app shell with DI and MongoDB wiring.
- Feature 7 [feat/07_docker_compose] Prepare docker-compose for local MongoDB with bind-mounted data volume and configurable path via .env.
- Feature 9 [docs/09_sql_server_backup_restore] Doc for backup of the VPS SQL Server and restore into a local SQL Server container.
