IF OBJECT_ID('crm.Enquiries') IS NULL
CREATE TABLE crm.Enquiries(
 Id uniqueidentifier PRIMARY KEY, FormScope uniqueidentifier NOT NULL, RequestKey uniqueidentifier NOT NULL,
 Digest char(64) NOT NULL, HomeId int NOT NULL REFERENCES catalog.Homes(Id),
 Buyer nvarchar(80) NOT NULL, Contact nvarchar(150) NOT NULL, Permission bit NOT NULL CHECK(Permission=1),
 ShareRef varchar(128) NULL, Stage varchar(15) NOT NULL DEFAULT 'New' CHECK(Stage IN ('New','Reviewing','Closed')),
 Note nvarchar(1000) NOT NULL DEFAULT '', Created datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
 UNIQUE(FormScope,RequestKey));
