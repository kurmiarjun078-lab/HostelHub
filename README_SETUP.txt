HostelHub - Setup (Hinglish)
============================
1. HostelHub.slnx / HostelHub.csproj ko Visual Studio 2022 mein kholo.
2. Pehli baar build par NuGet packages khud restore honge (internet chahiye).
3. F5 dabao. Pehli run par app khud:
     - HostelHub database banata hai (LocalDB: (localdb)\MSSQLLocalDB)
     - saare tables banata hai (Database/schema.sql)
     - admin login + demo data daalta hai
   Manually SQL run karne ki zaroorat nahi.

Login details
-------------
Admin   : admin@hostelhub.edu   / Admin@123
Student : rahul.sharma@university.edu (ya ENR-2023-001) / Student@123
          (Amit Kumar: ENR-2023-002, Jay Patel: ENR-2023-003, same password)
Naya student Register page se bhi ban sakta hai. Admin se add karo to
default password Student@123 hota hai.

Agar database error aaye
------------------------
- Login page par error message mein reason dikhega.
- SQL Server LocalDB install hona chahiye (Visual Studio ke saath aata hai).
- Dusra SQL Server use karna ho to Web.config mein connectionString "HostelHubDb" badlo.
