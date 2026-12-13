SET XACT_ABORT ON;
BEGIN TRAN;
IF OBJECT_ID('catalog.Homes') IS NULL
BEGIN
 CREATE TABLE catalog.Homes(
 Id int PRIMARY KEY, Title nvarchar(90) NOT NULL, City nvarchar(40) NOT NULL,
 Locality nvarchar(60) NOT NULL, Kind varchar(20) NOT NULL, Beds int NOT NULL,
 Sqft int NOT NULL, Paise bigint NOT NULL CHECK(Paise>0), Photo int NOT NULL,
 Published bit NOT NULL DEFAULT 1);
 CREATE INDEX IX_Search ON catalog.Homes(City,Beds,Paise,Id);
END;
INSERT catalog.Homes(Id,Title,City,Locality,Kind,Beds,Sqft,Paise,Photo)
SELECT n,title,IIF(n<=6,'Vijayawada','Rajahmundry'),area,kind,beds,sqft,CAST(lakh AS bigint)*10000000,photo
FROM (VALUES
(1,'Mango Court','Patamata','House',3,1680,85,0),
(2,'Krishna Terraces','Benz Circle','Apartment',3,1560,78,5),
(3,'Jasmine House','Poranki','Villa',4,2450,155,1),
(4,'The Verandah','Patamata','House',3,1820,90,3),
(5,'Canal View','Benz Circle','Apartment',2,1100,58,2),
(6,'Neem Grove','Poranki','Villa',3,1700,88,1),
(7,'Godavari House','Danavaipeta','House',3,2100,112,0),
(8,'The Brick Garden','Morampudi','House',2,1230,62,3),
(9,'Riverlight','Prakash Nagar','Apartment',3,1420,78,2),
(10,'Tamarind Court','Danavaipeta','Apartment',2,1120,56,5),
(11,'Palm Villa','Morampudi','Villa',4,2400,142,1),
(12,'The Courtyard','Prakash Nagar','House',3,1550,72,0)
) AS seed(n,title,area,kind,beds,sqft,lakh,photo)
WHERE NOT EXISTS (SELECT 1 FROM catalog.Homes WITH(UPDLOCK,HOLDLOCK) WHERE Id=n);
COMMIT;
