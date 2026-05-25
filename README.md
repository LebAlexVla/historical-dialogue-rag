# Historical Dialogue RAG

Web-приложение для диалога с историческими деятелями по подготовленным историческим текстам.

Пользователь выбирает деятеля, задаёт вопрос, система ищет релевантные фрагменты в его текстах и формирует ответ от лица этого деятеля. Ответ сопровождается источниками. Если подходящих материалов нет, приложение сообщает, что надёжный ответ дать нельзя.

## Технологии

- .NET 9
- ASP.NET Core
- Razor Pages
- Minimal API
- Qdrant
- Ollama
- Yandex AI Studio / DeepSeek, опционально для генерации ответа
- Markdown + YAML front matter
- Docker Compose

## Структура проекта

```text
src/
  HistoricalDialogueRag.Core/            # доменная логика, контракты, сценарии RAG
  HistoricalDialogueRag.Infrastructure/  # Qdrant, Ollama, Yandex AI Studio, чтение файлов
  HistoricalDialogueRag.Web/             # web-интерфейс, API, CLI-команды

tests/
  HistoricalDialogueRag.Tests/

data/
  corpus/                                # исторические тексты
  registry/                              # runtime-данные индексации
```

## Исторические тексты

Материалы исторических деятелей лежат в `data/corpus`.

```text
data/corpus/
  lenin/
    figure.json
    clean/
      april-theses-1917.md

  trotsky/
    figure.json
    clean/
      ...

  plekhanov/
    figure.json
    clean/
      ...
```

`figure.json` описывает исторического деятеля: имя, годы жизни, язык и стиль ответа.

Каждый `.md` файл в `clean/` — отдельный исторический текст с YAML metadata:

```md
---
documentId: trotsky-example-1905
figureId: trotsky
title: Название текста
author: Лев Давидович Троцкий
documentType: Article
year: 1905
sourceName: Викитека
sourceUrl: "https://..."
quality: Checked
---

Текст источника...
```

В индексацию попадают проверенные материалы с `quality: Checked`.

## Быстрый запуск

### 1. Запустить Qdrant

```bash
docker compose up -d
```

Панель Qdrant:

```text
http://localhost:6333/dashboard
```

### 2. Подготовить Ollama

Ollama используется для embeddings, то есть для поиска релевантных фрагментов по смыслу.

```bash
ollama pull nomic-embed-text
```

Если генерация ответа тоже должна идти локально через Ollama:

```bash
ollama pull llama3.1
```

Включить Ollama как генератор ответа:

```powershell
$env:Answers__Provider = "ollama"
```

### 3. Проверить материалы

```bash
dotnet run --project src/HistoricalDialogueRag.Web -- corpus validate --figure trotsky
```

### 4. Пересобрать индекс

```bash
dotnet run --project src/HistoricalDialogueRag.Web -- rebuild --figure trotsky
```

Для каждого деятеля индекс пересобирается отдельно.

### 5. Запустить сайт

```bash
dotnet run --project src/HistoricalDialogueRag.Web -- api
```

Открыть:

```text
http://localhost:5133
```

## Yandex AI Studio / DeepSeek

Yandex AI Studio можно использовать только для генерации финального ответа. Поиск по текстам всё равно использует Ollama embeddings и Qdrant.

```powershell
$env:Answers__Provider = "yandex"
$env:Answers__Yandex__BaseUrl = "https://ai.api.cloud.yandex.net/v1"
$env:Answers__Yandex__ApiKey = "your-api-key"
$env:Answers__Yandex__FolderId = "your-folder-id"
$env:Answers__Yandex__Model = "deepseek-v32"
```

API-ключи не нужно хранить в репозитории.

## API

API запускается той же командой, что и сайт:

```bash
dotnet run --project src/HistoricalDialogueRag.Web -- api
```

Получить список деятелей:

```http
GET /api/figures
```

Задать вопрос:

```http
POST /api/dialogue/ask
```

Пример запроса:

```json
{
  "figureId": "trotsky",
  "question": "Как вы понимаете роль политической борьбы?",
  "topK": 6,
  "minScore": 0.0
}
```

## CLI-команды

Проверить материалы:

```bash
dotnet run --project src/HistoricalDialogueRag.Web -- corpus validate --figure trotsky
```

Индексировать материалы:

```bash
dotnet run --project src/HistoricalDialogueRag.Web -- ingest --figure trotsky
```

Полностью пересобрать индекс:

```bash
dotnet run --project src/HistoricalDialogueRag.Web -- rebuild --figure trotsky
```

Запустить сайт и API:

```bash
dotnet run --project src/HistoricalDialogueRag.Web -- api
```
