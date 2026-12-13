IF OBJECT_ID('tracking.Grants') IS NULL
CREATE TABLE tracking.Grants(Id uniqueidentifier PRIMARY KEY, Expires datetime2 NOT NULL, Revoked bit DEFAULT 0 NOT NULL);
IF OBJECT_ID('tracking.Sessions') IS NULL
CREATE TABLE tracking.Sessions(
 Id uniqueidentifier PRIMARY KEY, GrantId uniqueidentifier REFERENCES tracking.Grants(Id) NOT NULL,
 Started datetime2 NOT NULL, LastSeen datetime2 NOT NULL, Shared varchar(128) COLLATE Latin1_General_100_BIN2 UNIQUE NOT NULL);
IF OBJECT_ID('tracking.Activity') IS NULL
BEGIN
 CREATE TABLE tracking.Activity(
 EventId uniqueidentifier PRIMARY KEY, Seq bigint IDENTITY, SessionId uniqueidentifier NOT NULL REFERENCES tracking.Sessions(Id),
 Kind varchar(16) NOT NULL, HomeId int NULL, Detail nvarchar(160) NOT NULL,
 Seconds int NOT NULL, Seen datetime2 NOT NULL);
 CREATE INDEX IX_Timeline ON tracking.Activity(SessionId,Seq);
 CREATE INDEX IX_Return ON tracking.Sessions(GrantId,LastSeen DESC);
END;
