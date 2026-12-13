USE LogiliCore;
IF (SELECT COUNT(*) FROM catalog.Homes WHERE Id BETWEEN 1 AND 12)<>12 THROW 50001,'Missing fixtures',1;
IF (SELECT COUNT(*) FROM catalog.Homes WHERE City='Vijayawada' AND Beds=3 AND Paise<900000000)<2 THROW 50002,'Search fixtures',1;
EXECUTE AS LOGIN='lg_core';
IF HAS_DBACCESS('LogiliTracking')=1 THROW 50003,'Core can reach tracking',1;
REVERT;
GO
USE LogiliTracking;
EXECUTE AS LOGIN='lg_track';
IF HAS_DBACCESS('LogiliCore')=1 THROW 50004,'Tracking can reach Core',1;
SELECT COUNT(*) AS ActiveGrants FROM tracking.Grants WHERE Revoked=0;
REVERT;
PRINT 'Verified seed and database isolation';
