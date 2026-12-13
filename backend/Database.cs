using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Dapper;
using Microsoft.Data.SqlClient;

class Database(DbContextOptions<Database> options):DbContext(options) {}

[DbContext(typeof(Database)), Migration("20261213000100_Initial")]
public class Initial:Migration {
 protected override void Up(MigrationBuilder m) => m.Sql("""
 CREATE TABLE City(Id int primary key, Name nvarchar(80) unique, Areas nvarchar(500));
 CREATE TABLE Property(Id int identity primary key, CityId int references City, Area nvarchar(80), Title nvarchar(120),
 Kind varchar(24), Beds int, Sqft int, Price bigint, Rent bit, Ready bit, Active bit default 1, Builder nvarchar(100));
 CREATE INDEX Browse ON Property(CityId, Rent, Active, Price, Id);
 CREATE INDEX Recent ON Property(Active,Rent,Id);
 CREATE TABLE Staff(Id int identity primary key, Name varchar(60));
 CREATE TABLE Visitor(Id uniqueidentifier primary key, Created datetime2 default sysutcdatetime(), Withdrawn bit default 0);
 CREATE TABLE Lead(Id int identity primary key, VisitorId uniqueidentifier null references Visitor,
 PropertyId int references Property, Name nvarchar(80), Contact nvarchar(120), Permission bit, Stage varchar(32) default 'New',
 OwnerId int null references Staff, Appointment datetime2 null, Notes nvarchar(1000) default '', Created datetime2 default sysutcdatetime());
 CREATE INDEX History ON Lead(VisitorId);
 CREATE TABLE Activity(Id uniqueidentifier primary key, VisitorId uniqueidentifier references Visitor, SessionId uniqueidentifier,
 PropertyId int null references Property, Kind varchar(32), Detail nvarchar(120), Seconds int, Created datetime2 default sysutcdatetime(), Points int null);
 CREATE INDEX Timeline ON Activity(VisitorId,Created desc) INCLUDE(Kind,PropertyId,Seconds,Points);
 CREATE INDEX Pending ON Activity(Created) WHERE Points IS NULL;
 CREATE INDEX Live ON Activity(Created desc) INCLUDE(VisitorId);
 CREATE TABLE Audit(Id bigint identity primary key, ActionName varchar(40), Target int, Created datetime2 default sysutcdatetime());
 """);
 protected override void Down(MigrationBuilder m)=>m.Sql("DROP TABLE Audit,Activity,Lead,Visitor,Staff,Property,City");
}

static class Seed {
 public static async Task Run(SqlConnection db){
 await db.OpenAsync();
 using var tx=db.BeginTransaction();
 if(await db.ExecuteScalarAsync<int>("select count(*) from City with(tablockx)",transaction:tx)==0){
 string[] cities=[
 "Rajahmundry|Danavaipeta,Alcot Gardens,Prakash Nagar,AV Road,Morampudi,Devi Chowk,Lalacheruvu,T Nagar,Innespeta,Bommuru",
 "Vijayawada|Benz Circle,Patamata,Poranki,Kanuru,Gannavaram,Auto Nagar,Gunadala,Moghalrajpuram,Bhavanipuram,Tadepalli",
 "Visakhapatnam|MVP Colony,Rushikonda,Madhurawada,Siripuram,Beach Road,Yendada,Gajuwaka,Dwaraka Nagar,Seethammadhara,Bheemili",
 "Hyderabad|Gachibowli,Kondapur,Madhapur,Kokapet,Narsingi,Jubilee Hills,Manikonda,Miyapur,Banjara Hills,Kukatpally",
 "Tirupati|Alipiri,Tiruchanur,Renigunta,Kapila Theertham,Akkarampalle,Padmavathi Nagar,MR Palli,Bairagipatteda,Korlagunta,Mangalam",
 "Bengaluru|Indiranagar,Whitefield,HSR Layout,Jayanagar,Hebbal,Marathahalli,Yelahanka,Sarjapur,Electronic City,Koramangala",
 "Chennai|Adyar,Anna Nagar,Velachery,OMR,Mylapore,T Nagar,Besant Nagar,Porur,Guindy,Thiruvanmiyur",
 "Kochi|Fort Kochi,Kakkanad,Edappally,Vyttila,Panampilly Nagar,Marine Drive,Kaloor,Aluva,Palarivattom,Thevara",
 "Mysuru|Gokulam,Vijayanagar,Kuvempunagar,Saraswathipuram,Jayalakshmipuram,Hinkal,Bogadi,Hebbal,Yadavagiri,Lakshmipuram"];
 await db.ExecuteAsync("insert City values(@id,@name,@areas)",cities.Select((s,i)=>new{id=i+1,name=s.Split('|')[0],areas=s.Split('|')[1]}),tx);
 await db.ExecuteAsync("""
 insert Staff select concat('Advisor ',value) from generate_series(1,10);
 insert Property(CityId,Area,Title,Kind,Beds,Sqft,Price,Rent,Ready,Builder)
 select c.Id,a.value,concat(choose(c.Id,'Godavari','Krishna','Bay','Deccan','Seven Hills','Cedar','Madras','Malabar','Chamundi'),
 ' ',choose(n%5+1,'Court','Grove','Gardens','House','Terraces'),' ',n),
 case when n%7=0 then 'Plot' when n%4=0 then 'Villa' when n%4=1 then 'House' else 'Apartment' end,
 iif(n%7=0,0,2+n%3),850+n*137%2100,iif(n%5=0 and n%7<>0,15000+n*121%65000,3500000+n*151723%24000000),
 iif(n%5=0 and n%7<>0,1,0),iif(n%8=3,0,1),concat('Habitat ',1+n%30)
 from (select value n from generate_series(1,1000)) s join City c on c.Id=1+(n-1)%9
 cross apply string_split(c.Areas,',',1) a where a.ordinal=1+((n-1)/9)%10 order by n;
 select value n,newid() id into #v from generate_series(1,5000);
 insert Visitor(Id,Created) select id,dateadd(day,-30,sysutcdatetime()) from #v;
 select n,id,value k,newid() sid into #s from #v cross join generate_series(1,3);
 insert Activity(Id,VisitorId,SessionId,PropertyId,Kind,Detail,Seconds,Created,Points)
 select newid(),id,sid,1+(n+k)%1000,iif(value%2=0,'active','view'),'',iif(value%2=0,15,0),
 dateadd(second,-(n*300+k*500+value*15),sysutcdatetime()),iif(value=1,2,0) from #s cross join generate_series(1,10);
 insert Lead(VisitorId,PropertyId,Name,Contact,Permission,Stage,OwnerId,Appointment,Created)
 select id,n,concat('Demo buyer ',n),concat('buyer',n,'@example.invalid'),1,
 choose(n%5+1,'New','Contacted','Qualified','Visit','Won'),1+n%10,
 iif(n%5=3,dateadd(day,n%20+1,sysutcdatetime()),null),dateadd(minute,-n*4,sysutcdatetime()) from #v where n<=500;
 """,transaction:tx,commandTimeout:120);
 }
 tx.Commit();
 }
}
