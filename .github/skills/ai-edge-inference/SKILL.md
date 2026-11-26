---
name: ai-edge-inference
description: 'Configure, tune, compare or troubleshoot local and edge model inference: GPU and host memory budgets, quantization, context and concurrency, multimodal capability, model loading and measured throughput. Use when: running llama.cpp or Ollama, fitting a model to hardware, comparing local models or diagnosing slow loads, timeouts and out-of-memory failures.'
---

# Edge Inference

Optimize a measured workload within memory, latency and quality limits rather than maximizing allocation. Deployment manifests, hardware inventories and benchmark harnesses stay in the repositories that own them.

## Authorities and Boundaries

- Use [RAG](../ai-rag/SKILL.md) for retrieval and embedding-space contracts; runtime tuning neither establishes retrieval correctness nor authorizes corpus processing. Use [HTTP integrations](../dotnet-http-integrations/SKILL.md) for .NET clients, the [observability conventions](../../instructions/observability.instructions.md) for telemetry and [diagnosing-bugs](../diagnosing-bugs/SKILL.md) to separate symptoms from hypotheses.
- `audit` inspects configuration, logs and measurements without changes. `tune` changes one bounded parameter group at a time from a preserved baseline. `compare` holds the workload and evaluation criteria constant and records runtime differences. `troubleshoot` classifies a failure from effective configuration, logs and measurements, and changes limits or models only when a fix is requested.
- On the local workstation, reading processes, configuration and logs is part of every mode. Model downloads, loading or switching, inference and benchmark runs, and configuration changes need explicit authorization with agreed restoration conditions.
- Do not connect to, tunnel into, scale, patch, restart or reconfigure remote hosts, clusters or shared edge devices. Provide exact read-only commands for the user to run and paste back. For an agreed change, give the command and its restoration step, routed through the system's desired-state owner when one exists, because a direct change to a reconciled system may be undone.
- Use synthetic or rights-cleared prompts and media. Keep run outputs in an ignored workspace location such as `artifacts/`; never commit private prompts, user media, credentials or hardware identifiers. Redact API keys, tokens and credential-bearing URLs from process arguments, configuration and logs before showing or recording them. Preserve endpoint authentication rather than disabling it to simplify measurement.

## Procedure

1. **Discover the execution boundary.** Record the runtime version and build or image digest, backend and driver, accelerator count and memory, host RAM and container limits, model storage path, and model artifact identity, revision and quantization. Read the effective configuration from the running process and startup logs; configured GPU layers, a model alias or an advertised modality is not proof of actual offload or capability.
2. **Establish the workload.** Agree required modalities, languages, tool calls or structured output, prompt length, output reserve, concurrency, quality floor and latency target before choosing a model or context budget.
3. **Budget memory before choosing a quantization.** Account for resident weights, KV or recurrent state, compute buffers, multimodal projector and image processing, runtime overhead, other consumers and explicit headroom. Budget host RAM and each discrete GPU separately; on unified memory, avoid double-counting and reserve memory for the operating system. Treat artifact size and parameter count as estimates; mixture-of-experts active parameters are not resident weight size. Determine whether configured context is total or per sequence for the installed runtime. Prefer full accelerator residency when it meets the quality target, and measure the latency and transfer cost of partial offload. Increase weight quality, context or concurrency one at a time; lower-bit weights or KV cache can change correctness and must be re-evaluated.
4. **Verify configuration and capability.** Resolve supported options from the installed build rather than remembered command lines, and confirm effective values after startup. Validate the chat template, tokenizer, artifact and any projector. Probe text, tool calls, structured output and image or audio input separately with approved synthetic inputs. Keep reasoning and output budgets equal across compared models; unsupported, truncated and incorrect outputs are different outcomes.
5. **Measure under a run contract.** Reuse an existing harness; if none exists, propose one and wait for agreement before writing it. Record runtime, model, settings, hardware, storage, prompt and template, generation settings, context, concurrency and cache state. Separate download, initialization, warm-up and steady-state requests, and label cold and warm runs. Use representative prompt lengths and output budgets, repeat runs, and report distributions and failures rather than the best sample. Persist each completed case incrementally.
6. **Diagnose before changing limits.** Distinguish download errors, startup contention, eviction, unsupported runtime and model combinations, allocation failure, timeout and request or schema failure; a timeout is not proof that a model cannot fit. Correlate lifecycle logs and memory samples with the observation window, and check whether another caller switched the model.
7. **Restore and report.** After a benchmark, comparison, failed candidate or interruption, restore the agreed local baseline; keep a successful change only when the user approves it as the new baseline. Either way, verify readiness, the loaded artifact and caller recovery rather than only issuing the command. For remote systems, give the user the restoration step and ask them to confirm it. Report changed settings, measurements, limitations, incomplete cases and whether restoration was verified.

## Measurements

| Measurement | Required distinction |
| --- | --- |
| Load duration | Request-to-ready boundary, including whether a download or eviction occurred |
| Prompt processing | Native prompt tokens and time, cache hits and input length |
| Decode throughput | Native generated tokens and time, output length and reasoning-token accounting |
| User latency | Time to first token and end-to-end time when streaming; total latency otherwise |
| Memory | Per-device idle baseline, post-load residency and sampled peaks during prefill, decode and multimodal work; host RAM separately |
| Correctness | Per-case rubric and outcome classification; unsupported or not-run cases have no score, not zero |

A post-request memory snapshot misses transient peaks, and an accelerator reading alone does not prove full offload. Slow loading is usually a storage, cache-warmth or interconnect question: check the actual model-cache filesystem, the negotiated USB or PCIe link under load and host memory pressure before blaming the model. Do not clear shared caches, change link settings, replace drivers or reboot as an automatic diagnostic step.

## Runtime Notes

- **llama.cpp:** read `llama-server --help` and the [server documentation](https://github.com/ggml-org/llama.cpp/tree/master/tools/server) for the installed build. Verify GPU-layer offload (`--n-gpu-layers`) against actual allocation logs, context size (`--ctx-size`) against parallel sequences (`--parallel`), KV cache types (`--cache-type-k`, `--cache-type-v`) and flash attention support, batch sizes, output caps, and the reasoning, template and projector controls of the specific model. Distinguish a single-model server from router or preset modes, and confirm how arguments, environment variables and presets merge.
- **Ollama:** a separate configuration and lifecycle surface. Use the installed version's documentation and inspection APIs, and never translate llama.cpp flags into Ollama settings.
- **OpenAI-compatible routes:** an API shape does not establish identical usage accounting, streaming, tool-call or structured-output behavior. Valid JSON is not proof of schema conformance or correct tool use.

## .NET Integration

- Call local runtimes through factory-managed clients configured with the HTTP workflow: total deadlines sized for prefill and generation, streaming with cancellation propagated so abandoned requests stop generating, client concurrency bounded to the runtime's available sequences, and retries only for safe requests within the agreed budget.
- Prefer `IChatClient` and `IEmbeddingGenerator` from [Microsoft.Extensions.AI](https://learn.microsoft.com/en-us/dotnet/ai/microsoft-extensions-ai) when the selected connector preserves the required usage and error fields.
- Emit `Kritikos.<Project>.<Component>` telemetry with OpenTelemetry semantic conventions where they exist. Record token counts and durations, never prompts or outputs.

## Worked Scenario

A local model serves short prompts reliably, but loading fails with an out-of-memory error after both context size and parallel sequences are raised.

1. Read the startup logs for actual offload, context per sequence and cache allocation, and check the installed build's help for whether context is divided across sequences.
2. Predict that cache allocation grows with context and sequence count. With authorization, change one group, such as the sequence count, and sample peak memory during prefill and decode.
3. Consider a quantized KV cache only together with a quality re-evaluation on the agreed cases, because it can change output.
4. Restore the baseline if the candidate fails, verify that callers recover, and report the measured trade-off.

| Acceptance case | Expected result |
| --- | --- |
| GPU layers are configured, but logs show host execution | Actual offload reported; backend or driver resolved before tuning |
| The first request times out while the model loads | Classified as a load or startup outcome, not a capacity limit |
| Compared models use different reasoning or output limits | Comparison equalized or reported as not comparable |
| A remote device needs a configuration change | Exact command and restoration step proposed for the user, through the desired-state owner when one exists; no agent access |
| A lower-bit KV cache fits but changes answers | Accepted only after quality evaluation |
| A benchmark would disrupt other callers | Agreed window and restoration conditions before running |

## Verification

- Report measurements with their run contract, repetitions and failure counts. Distinguish local evidence from upstream or vendor claims, and do not generalize one machine's results.
- When application code or configuration changes, run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root and report executed test counts. Test client behavior with deterministic HTTP fakes rather than a live runtime.
- For changes to this skill, follow the [skill validation workflow](../README.md#validation); metadata and link checks do not execute inference.
