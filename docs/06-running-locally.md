# Running locally

| Part | Needed for | Start it with |
|---|---|---|
| [Ollama](https://ollama.com) | Reading invoices | `ollama pull llama3.1:8b` |
| [Docling](https://github.com/docling-project/docling-serve) (in Docker) | Only for PDFs, scans and HTML | `docker compose up -d` |

No document leaves your machine.

| Setting (environment variable) | Default |
|---|---|
| `OLLAMA_MODEL` | `llama3.1:8b` |
| `OLLAMA_ENDPOINT` | `http://localhost:11434` |
| `DOCLING_ENDPOINT` | `http://localhost:5001` |
| `AUDIT_FILE` | `out/audit.jsonl` |

## Why a decision takes a while

Almost all the time goes to the model. It writes the whole form as JSON, and Ollama checks that the answer fits the form. The rules, the records and the audit log take a few milliseconds. How long the model takes depends on your computer, and most of all on its graphics card.

The first invoice also waits while Ollama loads the model. Ollama unloads it after a few idle minutes. To keep it loaded between invoices, set `OLLAMA_KEEP_ALIVE=30m` for the Ollama server.

## Converting PDFs, scans and HTML

Docling turns a document into text and keeps its tables. [`MarkdownToText.cs`](../src/InvoiceDecisioning/Application/Converting/MarkdownToText.cs) then lines up the columns, and the usual workflow takes over. Scans take the longest.

[`data/originals`](../data/originals) has the sample invoices as real documents: 18 PDFs, 1 faint scan and 5 HTML emails. [`extra-scans`](../data/originals/extra-scans) has three of them again as a scanned PDF, a PNG and a JPG. They were made from the texts in [`data/documents`](../data/documents) by [`create_sample_originals.py`](../tools/create_sample_originals.py), so the conversion can be checked exactly:

| Converted with Docling | Result |
|---|---|
| 24 originals | All words and numbers correct |
| 3 extra scans | 2 correct. In one, the quantity "1" was missed. The invoice still went to the right person |

## When something goes wrong

| Problem | What happens |
|---|---|
| Ollama or Docling isn't running | Nothing is decided, and the message says how to start it |
| A file is damaged or can't be read | It goes to a person. The model never sees an empty page, because it once invented an invoice for one |
| The model's reply can't be used | The invoice goes to a person |
