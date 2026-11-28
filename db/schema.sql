-- =============================================================================
-- crm-connector-lab Relational Schema (3NF)
-- Compatible with SQLite 3.35+ out of the box.
-- SQL Server (T-SQL) equivalents noted inline for reference:
--   INTEGER PRIMARY KEY AUTOINCREMENT -> INT IDENTITY(1,1) PRIMARY KEY
--   TEXT                              -> NVARCHAR(n)
--   NUMERIC(18,2)                     -> DECIMAL(18,2)
-- =============================================================================

PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS Accounts (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    Name        TEXT NOT NULL,
    Industry    TEXT NULL,
    Website     TEXT NULL,
    City        TEXT NULL,
    ExternalId  TEXT NULL UNIQUE,
    CreatedAt   TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP)
);

CREATE TABLE IF NOT EXISTS Contacts (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    AccountId   INTEGER NULL,
    FirstName   TEXT NOT NULL,
    LastName    TEXT NOT NULL,
    Email       TEXT NOT NULL UNIQUE,
    Phone       TEXT NULL,
    JobTitle    TEXT NULL,
    Source      TEXT NOT NULL DEFAULT 'Manual',
    ExternalId  TEXT NULL UNIQUE,
    CreatedAt   TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    UpdatedAt   TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    CONSTRAINT FK_Contacts_Accounts
        FOREIGN KEY (AccountId) REFERENCES Accounts(Id)
        ON DELETE SET NULL
);

CREATE TABLE IF NOT EXISTS Deals (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    AccountId   INTEGER NOT NULL,
    ContactId   INTEGER NULL,
    Title       TEXT NOT NULL,
    Amount      NUMERIC(18,2) NOT NULL DEFAULT 0 CHECK (Amount >= 0),
    Stage       TEXT NOT NULL CHECK (Stage IN (
                    'Prospecting',
                    'Qualified',
                    'Proposal',
                    'Negotiation',
                    'ClosedWon',
                    'ClosedLost'
                )),
    CloseDate   TEXT NULL,
    CreatedAt   TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    CONSTRAINT FK_Deals_Accounts
        FOREIGN KEY (AccountId) REFERENCES Accounts(Id)
        ON DELETE CASCADE,
    CONSTRAINT FK_Deals_Contacts
        FOREIGN KEY (ContactId) REFERENCES Contacts(Id)
        ON DELETE SET NULL
);

CREATE TABLE IF NOT EXISTS SyncLogs (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    SourceSystem    TEXT NOT NULL,
    RecordsFetched  INTEGER NOT NULL DEFAULT 0,
    RecordsUpserted INTEGER NOT NULL DEFAULT 0,
    Status          TEXT NOT NULL,
    Message         TEXT NULL,
    SyncedAt        TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP)
);

CREATE INDEX IF NOT EXISTS IX_Contacts_AccountId ON Contacts(AccountId);
CREATE INDEX IF NOT EXISTS IX_Contacts_Email     ON Contacts(Email);
CREATE INDEX IF NOT EXISTS IX_Deals_AccountId    ON Deals(AccountId);
CREATE INDEX IF NOT EXISTS IX_Deals_Stage        ON Deals(Stage);
