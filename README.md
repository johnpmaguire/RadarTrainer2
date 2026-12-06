# RadarTrainer

A standalone Blazor WebAssembly app targeting .NET 10.

## Run locally

Install the .NET 10 SDK and run `dotnet run --project RadarTrainer.csproj`. Open the URL printed by the development server.

## Lessons

The ordered sections and their lessons are in `wwwroot\data\course.json`; the first lesson is the home page. Display numbers (such as 1-2) are derived from the section and lesson positions, so reordering changes those numbers but not lesson IDs or URLs. Lesson content is in `wwwroot\data\lessons\<id>.json`, and image paths are relative to the application base URL. To add a lesson, add its JSON and images, then add a matching ID, unique number and title to a section in the intended order. The JSON number is an internal course-wide identifier, not the displayed section-relative number. Previous and next links follow the order across sections. Lessons can be opened directly at `lessons/<id>` and are currently all accessible; knowledge-check results are not saved between visits. Lesson 2-1 is a placeholder until its content is supplied.

## Deploy to GitHub Pages

1. In the GitHub repository, open **Settings > Pages** and set **Build and deployment > Source** to **GitHub Actions**. GitHub Pages must be available for the repository's visibility and plan.
2. Push to the `Main` branch, or run the **Deploy to GitHub Pages** workflow manually from the Actions tab. If the deployment branch changes, update the workflow trigger.
3. Once deployment succeeds, open `https://johnpmaguire.github.io/RadarTrainer2/`. The deployment environment also reports the site URL.

The workflow publishes the app and sets its base path to the repository name before publishing, so local development continues to use `/` and the offline asset manifest matches the deployed files. The `404.html` redirect supports direct navigation and refreshes on client-side routes. This workflow assumes a project site at `/<repository-name>/`; a custom domain or user/organization site at the domain root requires a different base path.

After deployment, verify the home page and a direct link to a client-side route in a fresh browser session. The published app uses a service worker for offline support, so check that an updated deployment is picked up as well. GitHub Pages serves static files only; any future server-side functionality requires a separate backend.
