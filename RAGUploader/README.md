# 📄 Full-Stack .NET RAG Document & Resume Assistant

A decoupled, production-style **Retrieval-Augmented Generation (RAG)** application built entirely in the **.NET ecosystem**. Users can upload PDF documents (such as resumes, technical manuals, or specifications), index them into a **Qdrant** vector database, and ask natural-language questions through a **Blazor WebAssembly** chat UI with verifiable page citations.

---

## 🏗️ System Architecture

```text
┌─────────────────────────┐      HTTP / JSON       ┌──────────────────────────────────────────┐
│   Blazor WebAssembly    │ ─────────────────────► │         ASP.NET Core Web API (.NET 9)    │
│      (ResumeRagUi)      │ ◄───────────────────── │              (ResumeRagApi)              │
└─────────────────────────┘   Answer + Citations   └────────────────────┬─────────────────────┘
                                                                        │
                                           ┌────────────────────────────┼────────────────────────────┐
                                           ▼                            ▼                            ▼
                              ┌─────────────────────────┐  ┌─────────────────────────┐  ┌─────────────────────────┐
                              │         PdfPig          │  │    Qdrant Vector DB     │  │   Google Gemini API     │
                              │  (PDF Text & Chunking)  │  │ (3072-Dim Vector Store) │  │  (Chat & Embeddings)    │
                              └─────────────────────────┘  └─────────────────────────┘  └─────────────────────────┘
```

### Key Features
* **Hybrid Search (Reciprocal Rank Fusion):** Fuses dense semantic similarity from Qdrant (`gemini-embedding-001`) with exact lexical keyword matching so conceptual queries and exact technical terms (e.g., `C#`, `.NET 9`, `JWT`, `Ocelot`) both rank accurately.
* **Grounded Answers with Citations:** Prompts `gemini-3.5-flash-lite` to answer strictly from retrieved context and returns source file names, page numbers, and RRF confidence scores.
* **Overlapping PDF Chunking:** Extracts page-aware chunks via **PdfPig** with configurable chunk size and overlap to preserve context across boundaries.
* **Resilient API Communication:** Configured with `Microsoft.Extensions.Http.Resilience` (retries with exponential backoff and jitter) to handle transient API rate limits and demand spikes.
* **Interactive API & Web UI:** Includes **Scalar OpenAPI** documentation (`/scalar/v1`) for backend testing and a responsive **Blazor WebAssembly** frontend with one-click knowledge base reset (`DELETE /api/rag/reset`).

---

## 🛠️ Tech Stack

| Layer | Technology |
| :--- | :--- |
| **Backend Framework** | C#, .NET 9, ASP.NET Core Web API |
| **AI Orchestration** | Microsoft Semantic Kernel (`Microsoft.SemanticKernel`) |
| **LLM & Embeddings** | Google Gemini API (`gemini-3.5-flash-lite` & `gemini-embedding-001`) |
| **Vector Database** | Qdrant (`CommunityToolkit.VectorData.Qdrant`, Docker) |
| **PDF Parsing** | PdfPig (`UglyToad.PdfPig`) |
| **Frontend Client** | Blazor WebAssembly Standalone App |
| **API Documentation** | Microsoft.AspNetCore.OpenApi + Scalar UI |

---

## 🚀 Getting Started

### Prerequisites
* [.NET 9 SDK](https://microsoft.com) (or .NET 8 / .NET 10)
* [Docker Desktop](https://docker.com)
* A free API key from [Google AI Studio](https://google.com)

### 1. Start Qdrant with Persistent Storage
Run Qdrant locally via Docker with a named volume so indexed documents persist across restarts:
```bash
docker run -d \
  --name qdrant \
  -p 6333:6333 \
  -p 6334:6334 \
  -v qdrant_data:/qdrant/storage \
  qdrant/qdrant:latest
```

### 2. Configure Your Google Gemini API Key
Navigate to the `ResumeRagApi` project folder and store your key securely using .NET User Secrets:
```bash
cd ResumeRagApi
dotnet user-secrets init
dotnet user-secrets set "GoogleAI:ApiKey" "YOUR_GOOGLE_AI_STUDIO_KEY"
```

### 3. Run Both Projects
1. Open the solution in **Visual Studio 2022/2026** (or run both projects via CLI).
2. Set **Multiple Startup Projects** so both `ResumeRagApi` and `ResumeRagUi` launch together.
3. Verify the API base URL in `ResumeRagUi/Program.cs` matches your API's `https` port in `ResumeRagApi/Properties/launchSettings.json`.
4. Press **F5** to open the Blazor chat app, upload a PDF, and start querying!

---

## 🔌 API Endpoints

| Method | Endpoint | Description |
| :--- | :--- | :--- |
| `POST` | `/api/rag/upload` | Accepts a `.pdf` multipart upload, chunks pages, generates embeddings, and upserts vectors into Qdrant. |
| `POST` | `/api/rag/ask` | Executes Hybrid RRF search and returns a grounded answer with page-level citations. |
| `DELETE` | `/api/rag/reset` | Drops and recreates the Qdrant collection to cleanly index a new document. |

---

## 🔮 Future Enhancements
* [ ] Server-Sent Events (SSE) token-by-token streaming in Blazor UI
* [ ] Multi-document filtering by candidate name or file metadata
* [ ] Automated retrieval evaluation benchmark (Recall@K & MRR)
