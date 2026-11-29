# RobotCodingPlatform.CodeGeneration

Инкрементальный source generator, который собирает регистрацию сервисов в одном месте.

## Идея

- `[PickMe]` помечаются статические методы-расширения для `WebApplicationBuilder`.
- `[Collector]` помечается **единственный** в проекте `partial`-метод-расширение для `WebApplicationBuilder`.
- Генератор создаёт тело `[Collector]`-метода, в котором последовательно вызывает все `[PickMe]`-методы.

Оба атрибута объявляются генератором (`RegisterPostInitializationOutput`), поэтому подключать
генератор как runtime-ссылку не нужно.

## Подключение

```xml
<ProjectReference Include="..\RobotCodingPlatform.CodeGeneration\RobotCodingPlatform.CodeGeneration.csproj"
                  OutputItemType="Analyzer"
                  ReferenceOutputAssembly="false" />
```

## Использование

```csharp
using RobotCodingPlatform.CodeGeneration;

namespace MyApp;

public static class FeatureExtensions
{
    [PickMe]
    public static WebApplicationBuilder AddFeatureServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<IFeatureService, FeatureService>();
        return builder;
    }
}

public static partial class PlatformExtensions
{
    [Collector]
    public static partial void AddPlatformServices(this WebApplicationBuilder builder);
}
```

Сгенерированное тело:

```csharp
public static partial void AddPlatformServices(this WebApplicationBuilder builder)
{
    global::MyApp.FeatureExtensions.AddFeatureServices(builder);
}
```

Вызов `builder.AddPlatformServices()` заменяет ручной список вызовов в `Program.cs`.

## Правила

`[PickMe]`-метод должен быть:

- статическим и не generic;
- методом-расширением (`this` у первого параметра);
- ровно с одним параметром;
- объявлен в доступном (public/internal) non-generic, non-file-local static-классе.

`[Collector]`-метод должен быть:

- единственным в проекте;
- `partial`-объявлением **без тела** (тело генерируется);
- статическим, не generic, `void`, методом-расширением с одним параметром;
- объявлен в top-level (не вложенном) static-классе.

Тип первого параметра `[PickMe]`-метода должен совпадать с типом параметра `[Collector]`-метода.

Порядок вызовов детерминирован: сначала по полному имени содержащего типа, затем по имени метода
(ordinal-сравнение). В сгенерированном коде используются полностью квалифицированные вызовы,
поэтому конфликты имён и `using`-и не важны.

## Диагностики

| Id | Серьёзность | Когда |
|---|---|---|
| `RCPCG001` | Error | `[PickMe]` не является подходящим статическим extension-методом с одним параметром |
| `RCPCG002` | Error | тип первого параметра `[PickMe]` не совпадает с параметром `[Collector]` |
| `RCPCG003` | Error | в проекте больше одного `[Collector]`-метода |
| `RCPCG004` | Error | `[Collector]`-метод не является `partial`-объявлением без тела или имеет неподходящую сигнатуру |
| `RCPCG005` | Error | `[Collector]`-метод объявлен во вложенном классе |
| `RCPCG006` | Warning | есть `[PickMe]`-методы, но нет `[Collector]`-метода |

## Отладка

Чтобы увидеть сгенерированные файлы:

```bash
dotnet build RobotCodingPlatform.Web/RobotCodingPlatform.Web.csproj \
  -p:EmitCompilerGeneratedFiles=true \
  -p:CompilerGeneratedFilesOutputPath=obj/generated
```

Результат появится в `obj/generated/RobotCodingPlatform.CodeGeneration/...`.
