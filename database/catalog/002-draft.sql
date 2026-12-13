IF NOT EXISTS (SELECT 1 FROM catalog.Homes WHERE Id=99)
INSERT catalog.Homes(Id,Title,City,Locality,Kind,Beds,Sqft,Paise,Photo,Published)
VALUES(99,'Unpublished example','Vijayawada','Patamata','House',3,1490,800000000,0,0);
