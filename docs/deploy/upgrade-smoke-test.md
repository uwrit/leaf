# Dependency Upgrade Smoke Test

Run this checklist against a staging deployment before merging any dependency upgrade PR. CI covers the server unit tests, the server and UI Docker images, and UI lint, type-check and production build. The UI has no automated tests, so everything below has to be checked by hand.

Each check names the dependencies it exercises. When a PR only touches some of them, you can limit the run to the related checks, but always do **Startup and sign-in**.

Record the result in the PR description: the build or commit tested, the database engine, the auth mode, and any checks skipped and why.

## Startup and sign-in
*ASP.NET Core, JwtBearer, System.IdentityModel.Tokens.Jwt, Serilog, axios, jwt-decode*

- [ ] API starts with no errors in the console or the log directory (`SERILOG_DIR`).
- [ ] A new log file is created, named the same way as before (for example `leaf-YYYYMMDD.log`), and requests are being written to it.
- [ ] The UI loads and signs in with your normal auth mode (SAML2 or UNSECURED).
- [ ] If you use Active Directory authorization: a user's roles and groups resolve correctly (`System.DirectoryServices.AccountManagement`).
- [ ] The attestation screen shows, accepts input, and the date shows correctly (*moment*).
- [ ] The session survives a page refresh. Signing out works.
- [ ] Inactivity timeout: the warning appears and the session ends on schedule.

## Find Patients
*Dapper, the database driver for your engine, SQL compiler, react-dnd, react-day-picker, react-countup, react-textarea-autosize*

- [ ] The concept tree loads, expands and searches.
- [ ] Drag a concept into a panel (*react-dnd*). The cohort count runs and the number animates (*react-countup*).
- [ ] Add a date range filter with the custom date picker (*react-day-picker*), then re-run.
- [ ] Build a sequence (event/encounter) query across two subpanels, then re-run.
- [ ] Open "Learn more" on a concept: the chart and text render (*recharts*, *react-textarea-autosize*).
- [ ] Show the generated SQL and copy it (*react-copy-to-clipboard*).
- [ ] Cancel a running query. The UI recovers.
- [ ] Save the query. Reopen it from My Leaf and run it again.

## Map
*leaflet, react-leaflet, react-leaflet-ant-path, react-leaflet-div-icon*

- [ ] Map tiles load. Endpoint markers and popups render, and counts animate.
- [ ] With federation enabled: the animated paths between nodes draw.

## Visualize and Timelines
*recharts*

- [ ] Demographic charts render, with tooltips on hover.
- [ ] Timelines: add a concept, and the chart renders and updates.

## Patient List
*react-paginate, react-dnd, Newtonsoft.Json*

- [ ] The patient list loads and paginates.
- [ ] Add a dataset column. Reorder columns by dragging.
- [ ] Export: the CSV download opens with correct columns. If configured, the REDCap export completes.

## Admin (admin user)
*react-ace, sql-formatter, Newtonsoft.Json, react-leaflet*

- [ ] Open a concept in the admin panel. The SQL editor highlights and formats code (*react-ace*, *sql-formatter*).
- [ ] Edit and save a concept, a dataset and a network endpoint. Reload and confirm the changes stuck.
- [ ] Network & Identity: the map preview renders.

## Federation (only if you federate)
*JWT signing and validation, HTTP client*

- [ ] A query fans out to partner nodes, including nodes **still on the previous version**, and their counts come back.
- [ ] A partner node can query this node.
- [ ] Partner identities/certificates refresh without errors in the log.

## Database engine
Run **Find Patients**, **Patient List** export and **Timelines** against each engine you deploy on. Engines you don't use only need to compile.

- [ ] SQL Server
- [ ] PostgreSQL
- [ ] MySQL / MariaDB
- [ ] Oracle
- [ ] BigQuery
