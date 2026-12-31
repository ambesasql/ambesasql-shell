# AmbesaSQL® console

The console `ambesasql`. It is not a NuGet package: it is downloaded, and it goes with AmbesaSQL® Server.

| Project | How you get it |
|---|---|
| `AmbesaSql.Shell` | With AmbesaSQL® Server, or [downloaded alone](https://ambesasql.com/download) |

```
ambesasql -h db.example.com -d Shop -U ana                                   # interactive: write the SQL and send it with \end
ambesasql -h db.example.com -d Shop -U ana -t -c "SELECT * FROM Orders;"     # one script, with its rows in a table
```

The password is always asked, without showing it: it never goes in the command line. `ambesasql --help` lists every parameter, and its guide is at <https://docs.ambesasql.com/console>.

## Building

```
dotnet build
```

It needs the .NET 11 SDK. `AmbesaSql.Client`, the only package it references, comes from nuget.org.

## License

The source is visible, not free: you may read it, not use, change or redistribute it. See [LICENSE.md](LICENSE.md). What is compiled from it is used under the EULA ([EULA.txt](EULA.txt)).

© Sergi Ortiz Gómez. AmbesaSQL® is a registered trademark.