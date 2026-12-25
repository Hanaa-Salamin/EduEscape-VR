# Database

MySQL database design and scripts.

## What goes here

- `schema.sql`: creates the tables. Generated from the EF Core migration in `backend/EduEscape.Api/Migrations`; the API applies
  that migration by itself at every start, so running this file by hand is not needed.
- Initial content (administrator, components, questions, options): `backend/EduEscape.Api/Data/DbSeeder.cs`, also automatic.

## Tables

| Table | Stores |
|---|---|
| Admins | Administrator accounts |
| Components | The five networking components |
| Questions | The five quiz questions |
| Options | Answer options and the correct answers |

Player data and scores are not stored.
