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

## Why a decision takes about 30 seconds

Measured on a laptop with an RTX 4050 (6 GB):

| Part | Time |
|---|---|
| Loading the model (first invoice, or after 5 idle minutes) | about 8 s |
| Writing the form as JSON | 10 to 16 s |
| Ollama checking the output against the form | 10 to 17 s |
| Rules, records and audit | a few milliseconds |

Before a demo, set `OLLAMA_KEEP_ALIVE=30m` for the Ollama server, so the model stays loaded between invoices. A smaller model doesn't help much: gemma3:4b took 18 to 22 seconds.

## Converting PDFs, scans and HTML

Docling turns a document into text and keeps its tables. [`MarkdownToText.cs`](../src/InvoiceDecisioning/Application/Converting/MarkdownToText.cs) then lines up the columns, and the usual workflow takes over. A document takes 2 to 17 seconds, and scans are the slowest.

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
