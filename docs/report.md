---
title: report.md

---

# Bison Project Report

**ITU BDSA 2026 Group 15**

Anne Kjær Vestbo Nielsen, akjn@itu.dk, *GitHub: Anne174-boop*

Jon Theodor Tärnberg, jota@itu.dk, *GitHub: JonTheo1999*

Line Alma Breitenstein Nissen, laln@itu.dk, *GitHub: librni*

Lærke Vestergaard Roest, lroe@itu.dk, *GitHub: laeveroest*

Nicklas Christian Gyldendal Reeves Stefansen, ncst@itu.dk, *GitHub: nicklasreeves*

## 1 Design and Architecture of Bison

Bison is a web application where users can share and discuss observations. This chapter describes how the application is designed, from the domain model/structure of the code to the deployed application. It shows how users move through Bison, and how the special feature was built.

### 1.1 Domain Model

The Bison application domain shows the main entities of the program and how they interact with each other.

![Bison Domain Model](https://hackmd.io/_uploads/Skv1qSb-mx.png)\
*Figure 1: UML class diagram of the Bison domain model.*

#### Posts

`Observation`, `Comment`, and `Proposal` inherit common properties from the abstract class `Post`. Posts marked as deleted are excluded from normal queries. An observation may include a photograph with a license, and can have multiple comments and proposals, each of which belongs to a single observation. Observations and proposals both refer to a taxon, and taxa form a hierarchy through their parent and children.

#### Authors and Users

`Author` represents the author of a post, while `IdentityUser` represents a user account managed by ASP.NET Core Identity. The two classes are not directly related in the model, which is why `IdentityUser` stands alone in Figure 1. Instead, Bison matches them by email. The relationship between Post and Author is optional, which allows an observation to remain visible after its author is anonymised through the "Forget me!" feature.

#### Likes

`ObservationLike` represents a like assigned to an observation. Its composite primary key consists of `ObservationId` and `UserId`, ensuring that each user can like an observation only once. UserId is stored without a foreign key constraint to IdentityUser, allowing likes to remain after a user account is deleted.

#### Summary

Sharing properties through `Post` avoids repeated code, and separating authors from accounts makes it possible to delete a user's personal information without losing their observations.

### 1.2 Architecture — In the small

#### Layers
The code base follows the onion architecture with three layers, each implemented as a separate .NET project, as shown in Figure 2. 

![OnionForeal](https://hackmd.io/_uploads/BJ4AI9-W7l.png)\
*Figure 2: Onion Architecture of the Bison project.*


`Bison.Core` is the center, making it the domain layer. It contains domain models, such as `Observation`, `Comment`, `Proposal`, `Author`, `Taxon` and `ObservationLike`, and the Data Transfer Objects (DTO). 

`Bison.Infrastructure` surrounds the core. It handles persistence through Entity Framework Core (BisonDBContext, migrations, and repositories), and contains the services, such as ObservationService, as well as FilterService and Dafny Wrapper. 

`Bison.Web` and tests are the exterior layer. `Bison.Web` is the project's UI-layer. It contains Razor Pages, static files and `Program.cs`, which configures the application.

Tests depend on the application code, but no layer depends on them. They are split into two projects, `Bison.Tests` and `Bison.Web.UITests`.

#### Dependencies

Dependencies point inward. `Bison.Web` references `Bison.Infrastructure` and `Bison.Core`. `Bison.Infrastructure` references `Bison.Core`, `Bison.Core` references neither of these packages. Its only external package is `CsvHelper`. Domain can change independently of the database and UI. 

This project uses dependency injection to reduce coupling. Services and repositories are registered in `Program.cs` and received through constructors - for instance, `ObservationService` depends on the interface `IPostRepository`, rather than the specialized `PostRepository`. This makes the repository replaceable by a test double. 

#### Design Tradeoffs

The application does not follow the onion architecture strictly: 

- **Interfaces are in the outer layer**. `IPostRepository` and the service interfaces are in infrastructure, but should ideally be situated in `Core` or an application layer. Since the abstraction belong to the project that implements them, replacing the `Infrastructure` with another technology, would make it necessary to rewrite all interfaces, and everything that references them. 


- **There is no separate application layer**. Business logic, such as validation, when creating observations, is in `Infrastructure` together with data access. This has made the project simpler to navigate, but the cost is that validation in `ObservationService` lives in the same project as data access. It cannot be used without also using the `Entity Framework Core`, making the boundary blurry. 

- **The handling of CSV is in `Core`.** `Core` embeds `joined.csv` and depends on the CsvHelper library. In a stricter design, reading files would belong in `Infrastructure`, leaving `Core` free of external packages. This was done for convenience, but it makes the innermost layer depend on an external library. 

Overall these tradeoffs has been considered acceptable based on the size of the project. 

### 1.3 Architecture — Deployed Application

Bison is a client-server application, where the client is a web browser on the user's device, and the server is the web application, hosted on Microsoft Azure App Service. The lines in Figures 3 and 4 show how the different components communicate with each other.

#### Client

The figure below shows the client as the node **User's Device** and how it communicates with other entities.

![Deployed_Client](https://hackmd.io/_uploads/rJudbSbWQx.png)\
*Figure 3: Users's device and communication with Azure App Service and GitHub*

The browser shows the pages it gets from the server, and how both authenticated and unauthenticated users interact with the Bison application through links, forms and buttons. The line to the server from the client shows the HTTPS requests the interaction creates: GET requests fetch pages, and POST requests send changes, such as new observations, proposals, comments and likes.

#### Server

The server is hosted on Azure App Service, which runs Bison.Web, the ASP.NET Core application.

![Deployment_Server](https://hackmd.io/_uploads/rkEMgrb-Xe.png)\
*Figure 4: Architecture of the deployed application*

It handles each request, runs the application logic, and sends a response back to the browser. For a GET request, this is usually an HTML page generated by Razor Pages. For instance, when an authenticated user likes an observation, the server saves the like and redirects the browser. The browser then fetches the updated page.

#### Data Storage and External Authentication

Only the server has access to the stored data. It uses `Entity Framework Core` to read and write to a SQLite database. Uploaded pictures are saved as files in `wwwroot/uploads`, while the database only stores their URLs (Figure 4).

GitHub is used for the authentication of users. GitHub is an external service outside of Azure. If a user logs in with GitHub, the browser is redirected to GitHub and then back again to the Bison application. The server also contacts GitHub directly to verify the login. ASP.NET Core Identity manages the user accounts and thereby provides a level of security.

### 1.4 User Activities

User activity in the Bison application is reliant on users being authenticated or not.

![Activity_Diagram_User_Activities](https://hackmd.io/_uploads/SyT5scZ-Qe.png)\
*Figure 5: Activity Diagram. User journey through the Bison application.*

- The **yellow** node is a merge node. 
- The **grey** node is a decision node that splits the activity into two paths, depending on whether the user is authenticated or not. 
- The **red** decision node shows the activities available to a user who is not authenticated, while the **green** decision node shows the activities available to a user who is authenticated. 
- The two **blue** nodes are validation nodes, which split the activity into a valid and an invalid path. 
- Finally, the **pink** node shows the activities the user can perform on the "About Me" page.

#### Without Authentication

All users start on the "Public Observations" page. Not being authenticated, they can only browse observations and sort by recency/popularity. They can also go into the observation and see its details, comments and proposals. If they try to open a page that requires login, they are redirected.

#### Registration and Authentication

Users can register with an email and password or with GitHub. If the login is invalid, Bison shows an error, and the user can try again. Authenticated users can do everything above, and also create new observations. They can also like observations, write comments, and propose a taxon for an observation. "My Observations" shows a user's own observations, and "My Favourites" shows the liked ones.

### 1.5 Sequence of Functionality/Calls through Bison

A user's request can be illustrated as a sequence diagram. In chronological order and vertically, the diagram shows what happens when an unauthenticated user opens the Bison Web application. 

![Sequence Diagram Bison Report](https://hackmd.io/_uploads/ByQE29ZbQl.png)\
*Figure 6: UML sequence diagram. Illustrates the flow of messages and data through the Bison application*

The sequence goes from the initial HTTP request, through the calls in the application and the queries to the database, to the completely rendered page that is returned to the user. 

### 1.6 Own Feature

The like feature was chosen as a natural extension of Bison, allowing users to express interest in observations and save them for later.

#### Like Functionality

Authenticated users can like and unlike observations on the "Public Observations" page. Liked observations appear on the “My Favourites” page, where users can also remove their likes. Unauthenticated users can view public like-counts. Observations can also be sorted by popularity, displaying the most liked observations first.

#### Implementation

The feature follows the onion architecture. `ObservationLike` in `Bison.Core`, the service and repository in `Bison.Infrastructure`, and the pages in `Bison.Web`.

When an authenticated user clicks like or unlike, the Razor Page reads the user's ID from the login session, so users can only modify their own likes. It then calls `ObservationService`, which passes the update to `PostRepository` through `IPostRepository`. The repository adds or removes the like in the database, where the primary key described in Section 1.1 prevents duplicates.

If the observation does not exist, the Razor Page returns a 404 response. Otherwise, the browser is redirected to the same results page, which displays the updated like count.

#### Interaction with other features

When a user completes the "Forget me!" flow, their account is deleted, but their likes still contribute to the public like counts, as explained in Section 1.1. Users can choose to keep their observations anonymised or have them soft-deleted. Soft-deleted observations, including their likes, are excluded from the public list and "My Favourites".

The like feature also works together with the sorting of observations. On the Public Observations page, users can choose to sort by popularity instead of date. The Bison application then counts the likes on each observation and shows the most liked ones first.

#### Development and CI/CD 

The feature was developed across several pull requests, gradually introducing like storage, like and unlike functionality, public like counts and the "My Favourites" page.

GitHub Actions builds and tests the application on pull requests. Integration tests cover duplicate likes, removing likes, favourites and popularity sorting. Changes pushed to main trigger automatic deployment to Azure App Service.

## 2 Process

This chapter describes how the group worked together on Bison. It covers how the application is built, tested, released, and deployed, and how the work was organised from issue to merged code. It also explains how to run Bison and its test suites locally.

### 2.1 Build, Test, Release, and Deployment

The code is developed on feature branches and merged through pull requests. 

![ActivityFlow_2](https://hackmd.io/_uploads/BJbAk2W-Qe.png)\
*Figure 7: The UML Activity Diagram shows how the Bison application is built, tested, released and deployed*

On every pull request, GitHub Actions builds the solution with `dotnet build --no-restore` and runs unit and integration tests with `dotnet test --no-build`. When changes are pushed or merged to main, a separate workflow builds and publishes the web application and deploys it to Azure App Service. GitHub releases are not created on merges to main, but only when a version tag is pushed. The deployed application is available at [[bdsagroup15bison]](https://bdsagroup15bison-cgasdggzfrheb4cx.germanywestcentral-01.azurewebsites.net/). 

#### Building and testing the application

The GitHub Actions workflow (`dotnet-starter.yml`) is triggered whenever a pull request is opened or updated

* Checks out the repository
* Sets up .NET 8 and restores dependencies with `dotnet restore`
* Builds the application with `dotnet build --no-restore`
* Installs Chromium to run Playwright browser tests and runs automated tests using `dotnet test --no-build.`

If any of the checks fails, the workflow is flagged as not successful.

#### Releasing the application

The workflow `dotnet-executable.yml` is triggered when a git tag starting with “v” is pushed to the repository. 

* Builds and tests the solution in 'Release Mode'. 
* If all tests pass, `dotnet publish` will create separate executables for Windows, Linux and macOS. Each version is compressed into a ZIP file and affiliated with a GitHub Release. 

#### Deploying the application

The workflow `main_bdsagroup15bison.yml` is triggered when new commits are pushed to main branch or when triggered manually.

* Build and publish a Web application in Release mode. 
* The published application is uploaded as an artifact, allowing the deployment job to access the files. 
* The deployment job downloads the artifact, authenticates with Azure and deploys the application to Azure App Service.

### 2.2 Team Work

#### How the Group Worked

It has been a priority to the group to build a solid foundation and set up structures that nurtured a learning environment for each member. The group therefore made an effort to build a schedule and routines that worked for all and adapted it to each member of the group.

#### Project Board
All issues in the project board were resolved with clear communication and division of tasks.

![image](https://hackmd.io/_uploads/S1ZKRqZWQl.png)\
*Figure 8: Project Board from GitHub and descriptions for each section.*

Structuring the project board like this created transparency for each task and made the status of each issue visible to the other group members. 

A section of the project board was dedicated to the assigned user stories. User stories were used to describe the desired functionality from a user's perspective when creating issues. 

#### From Issue to Merge

When working on tasks, each member had a sparring partner that worked on a similar task or a task that had to be completed first. At times it was decided that certain issues or merges had to be done with all group members present. In these scenarios a sort of group programming was used where one member sat with the code open and then each took turn to contribute with inputs. 

![Workflow_2](https://hackmd.io/_uploads/rJ59y2Z-Xx.png)\
*Figure 9: Flow of activities. Yellow boxes represent work as a group, and blue boxes represent individual work*

The development process primarily relied on feature branches, but the group has tried to lean more towards trunk-based merging where only small changes were integrated into main within shorter periods of time, to avoid long-lived feature branches and merge conflicts. Code reviews were done in-person as it was decided that sitting next to the person in charge of the issue made the reviews work more efficiently.

#### Limitations

All required features have been implemented as described in the previous sections. The two issues left in the backlog are not tasks, but templates for how to write and start on an issue. However, some limitations remain in the code:

- **Emails as usernames:** Bison uses the email as username, so a user's email is shown publicly on their posts. For security measures the program preferably would let users choose a username or auto-generate one.
- **Filtering by taxon:** Observations can be filtered through the URL, but there is no filter option on the page.
- **Sorting:** The chosen sorting is lost when the user goes to the next page.
- **Primary Key of User:** User uses `UserID` as its primary key. For more consistency it would have been better to use e-mail. The primary key differs between observations and likes and adds unnecessary complexity to the code.
- **Sufficient Tests:** If more time had been given for this project, the program should have been tested more thoroughly. It has been prioritised to test the more critical parts of the code.

### 2.3 How to make Bison work locally

This section is a step-by-step guide to running Bison locally, from cloning the repository to opening the application in a browser. 

#### Prerequisites
 - Git
 - .NET 8.0.0 SDK
 
#### Clone and run
Run the following commands in the terminal:

```bash
git clone https://github.com/ITU-BDSA2026-GROUP15/Bison
cd Bison
dotnet run --project src/Bison.Web
```

#### Expected result

The project builds, and the terminal shows ```Now listening on: http://localhost:5273```. Open that address in a browser to see the "Public Observations" page. From here, you can register as a user, log in, create observations, comments and proposals, and like observations. To stop Bison, press ```Ctrl+C``` in the terminal.

Data is saved to a local SQLite database, `bison.db`, in the system's temporary folder, unless the ```BISONDBPATH```environment variable specifies another path. It is separate from the deployed application's database. The database is created and seeded automatically at startup. 

GitHub login is available, but it is required that the GitHub client ID and secrets are configured in user secrets. Registration with email and password also works.

### 2.4 How to run Test suite locally

This section explains how to run the test suite locally and what the different tests cover. It assumes that the repository has already been cloned, as described in Section 2.3.

#### Prerequisites

In addition to the prerequisites above, the UI tests require PowerShell (`pwsh`) to install Playwright browsers. From the repository root, run the following commands once: 

```bash
dotnet build
pwsh test/Bison.Web.UITests/bin/Debug/net8.0/playwright.ps1 install
```

#### Running the tests

After installing Playwright, run all tests by using the following commands:

```bash
dotnet test
```

To run a specific project only: 
```bash
dotnet test test/Bison.Tests
dotnet test test/Bison.Web.UITests
```

#### Types of tests

**`Bison.Tests`**. These tests check the code and the server without a browser:

- **Unit tests** test individual functionality. They cover creating observations, comments, and proposals with valid and invalid input, such as an empty text or an unknown taxon. 
- **Integration tests** test that components work together with a database, for example when liking observations.
- **API tests** send HTTP requests to Bison and check the responses, for example that unauthenticated users cannot like an observation and are redirected to the login page.
- **Fuzz tests** check that observations are handled correctly with randomly generated input.

**`Bison.Web.UITests`**. These tests use Playwright to simulate a user in a real browser:

- **Navigation:** The right links are shown, depending on whether the user is authenticated.
- **Registration and login:** A new user can register and later log in again with the same account.
- **Pictures:** A picture is loaded and shown with the right observation.
- **Creating an observation:** A user logs in and creates an observation, which then appears on both their own timeline and the public page.
- **"Forget me!":** A user registers, creates an observation, and deletes their account. The tests check both choices: that the observation is either removed or shown as "deleted user", and that the user can no longer log in.

## 3 Ethics

This chapter covers the license chosen for Bison and what it means for others who want to use the code. It also describes how LLMs have been used throughout the project, how their outputs have been validated, and what could be learned from using them in this project.

### 3.1 License

#### Choice of License 

The MIT License was chosen for the Bison application because it is short and easy to understand. Others are free to use, change, and share the code, as long as they include the copyright and license notice. Its permissive nature makes it suitable for an open-source project, as it encourages reuse and further development with minimal restrictions. The full text can be found in the `LICENSE` file at the root of the repository.

#### What the License Does Not Cover

The MIT License only applies to the Bison application's source code. Third-party components remain subject to their own licenses. Images uploaded to Bison are covered by the Creative Commons license selected by the user for each image.

### 3.2 LLMs, ChatGPT, CoPilot, and others

#### Tools and Attribution

During development, the LLM that has been used for the project has primarily been Claude. Other than Claude, ChatGPT was used to some extent. Where LLM contributed to code, it has been registered as a co-author of the commit.

#### Understanding and Planning Tasks

To understand what is asked of you, when refactoring, building and deploying an application for the first time, the group has used AI to clarify requirements before starting the weekly projects, and to help divide the work into smaller, more manageable tasks. AI also helped the group understand the tasks in a wider context.

AI has also been used to help write some of the later issues, by prompting it with the project description and the existing issue-draft from the project board. This method of working was only implemented once every member of the group was comfortable writing issues themselves, ensuring it was a skill everyone had acquired before outsourcing it. Likewise AI has been used to help re-write and correct parts of this report. AI was only applied as a part of the later stages in writing, such as drafting smaller phrasings and proofreading.

#### A Learning Tool, Not a Shortcut

It was of utmost importance for the group not to rely on AI to solve tasks, but to use it as an additional TA that could support the learning experience. There was a consensus about always trying to work something out without AI first, and considering what question actually needed to be answered. Every group member used AI to some extent, but a common denominator for all members was prompting it to not just generate code immediately. Rather, the focus of asking an AI for assistance, was first and foremost to help guide the group as students.

#### Code and Comments

For instance, the group used LLMs to help set up test structures before writing tests, or for debugging and assistance in refactoring. At other times the group only used it to understand requirements and discuss the finished work. It proved helpful to use AI to proofread the code when working in an entirely new language.

Throughout the project, comments were written to ensure complete understanding of the code, and to make it easier for other members to continue the work. AI was also used to make comments more consistent and easier to understand for developers outside the group. AI also proved helpful in translating comments from Danish to English. The use of AI made writing comments more accessible, as less time could be spent on spelling and phrasing and more on the code itself.

#### Validation

The following steps were used to validate AI-suggested code:

1. **Understand:** Reading the suggested code or planned out actions, and comparing it with the task and what was taught in class. Keeping complex code to a minimum, and not using solutions that could not be explained or justified.
2. **Correct and test:** Correcting the code and running tests. For example, Claude helped set up the structure of some tests, and hereafter the tests themseles were written to ensure the quality of the code. At last tests were run and bugs fixed until all tests passed.
3. **Do automated checks and review:** On pull requests, GitHub Actions built the solution and ran the test suite. The group members also reviewed each other's code and walked through it together once a week.

#### Reflection

AI definitely sped up the development, mainly by optimising workflow and routine work once the skill had been learned. However, writing actually helpful prompts and checking the answers also took time. It was less helpful when not understanding the context. There is a definite trade-off when using AI in a learning situation. But for the process, it improved the understanding and workflow, and made it easier to see the bigger picture in a large application.