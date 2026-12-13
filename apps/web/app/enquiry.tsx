"use client";
import { useState, useRef, useEffect, FormEvent } from "react";
import { allowed, eventApi, record } from "./activity";
async function send(action: string, data: object) {
  return fetch("/requests/" + action, {
    method: "POST",
    headers: { "Content-Type": "application/json", "X-Logili": "1" },
    body: JSON.stringify(data),
    signal: AbortSignal.timeout(15000),
  });
}
export function Enquiry({ id }: { id: number }) {
  const [open, show] = useState(false),
    [canShare, enable] = useState(false),
    [busy, setBusy] = useState(false),
    [error, say] = useState(""),
    [receipt, done] = useState("");
  const pending = useRef<object | null>(null);
  useEffect(() => {
    const update = () => enable(allowed());
    update();
    window.addEventListener("storage", update);
    window.addEventListener("consent", update);
    return () => {
      window.removeEventListener("storage", update);
      window.removeEventListener("consent", update);
    };
  }, []);
  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (busy) return;
    setBusy(true);
    say("");
    try {
      if (!pending.current) {
        const data = new FormData(e.currentTarget);
        const form = await send("form", {});
        if (!form.ok) throw Error();
        let shareRef = null;
        if (allowed() && data.has("share")) {
          try {
            const reply = await Promise.race([
              eventApi("share"),
              new Promise<null>((resolve) =>
                setTimeout(() => resolve(null), 900),
              ),
            ]);
            if (reply) shareRef = (await reply.json()).reference;
          } catch {}
        }
        pending.current = {
          scope: (await form.json()).scope,
          key: crypto.randomUUID(),
          homeId: id,
          buyer: data.get("buyer"),
          contact: data.get("contact"),
          permission: data.has("permission"),
          shareRef,
        };
      }
      const response = await send("submit", pending.current);
      if ([400, 401, 404, 409].includes(response.status)) {
        pending.current = null;
        say(
          response.status === 400
            ? "Enter a valid phone number or email and your name."
            : response.status === 404
              ? "This home is no longer available."
              : "The form expired or changed. Check before sending again.",
        );
        return;
      }
      if (!response.ok) throw Error();
      done((await response.json()).receipt);
    } catch {
      say("Could not confirm delivery. Retry the same request.");
    } finally {
      setBusy(false);
    }
  }
  if (receipt)
    return (
      <div role="status">
        <h3>Request saved</h3>
        <p>Unverified enquiry · {receipt.slice(0, 8)}</p>
        <p>This demo makes no calls or messages.</p>
      </div>
    );
  if (!open)
    return (
      <button
        onClick={() => {
          record("form");
          show(true);
        }}
      >
        Request a callback
      </button>
    );
  return (
    <form className="enquiry" onSubmit={submit}>
      <p>Use fictional details. This demo sends nothing.</p>
      <fieldset disabled={busy || !!pending.current}>
        <label>
          Name
          <input
            name="buyer"
            autoComplete="off"
            minLength={2}
            maxLength={80}
            required
          />
        </label>
        <label>
          Phone or email
          <input
            name="contact"
            autoComplete="off"
            maxLength={150}
            placeholder="buyer@example.invalid"
            required
          />
        </label>
        <label>
          <input name="permission" type="checkbox" required /> I agree to a
          response about this property.
        </label>
        {canShare && (
          <label>
            <input name="share" type="checkbox" /> Share this browsing session
            with this enquiry (optional).
          </label>
        )}
      </fieldset>
      {error && <p role="alert">{error}</p>}
      <button disabled={busy}>
        {busy ? "Saving…" : pending.current ? "Retry request" : "Save request"}
      </button>
    </form>
  );
}
