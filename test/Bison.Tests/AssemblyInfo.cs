// Settings that apply to the WHOLE test project. 
// Temporary solution. Right now the tests fail on Github actions
// due to race conditions. Paginationtests and apitests both start 
// the webapp, but in Program.cs line 11 (if (!File.Exists(dbPath)))
// each startup checks whether the real bison.db exists


// xUnit runs test classes concurrently. On GitHub Actions
// bison.db does not exist, so both apps get "no" and run schema.sql against
// the same file at the same time. One of them manages to create the table user first,
// and the other fails with "table user already exists".
[assembly: CollectionBehavior(DisableTestParallelization = true)]
