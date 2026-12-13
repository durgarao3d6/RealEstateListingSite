"use client";
import { useEffect, useState } from "react";
const pref = "logili.analytics";
export const allowed = () => localStorage.getItem(pref) === "yes";
export async function eventApi(action: string, data?: object) {
  const response = await fetch("/events/" + action, {
    method: "POST",
    headers: { "X-Logili": "1", "Content-Type": "application/json" },
    body: JSON.stringify(data || {}),
    keepalive: true,
    signal: AbortSignal.timeout(5000),
  });
  if (response.status === 401 && allowed()) {
    localStorage.removeItem(pref);
    window.dispatchEvent(new Event("grant-expired"));
    window.dispatchEvent(new Event("consent"));
  }
  if (!response.ok) throw Error("Tracking unavailable");
  return response;
}
const current = () =>
  Number(location.pathname.match(/^\/property\/(\d+)/)?.[1]) || null;
export function record(kind: string, seconds = 0) {
  if (!allowed()) return;
  const p = new URLSearchParams(location.search);
  function option(key: string, choices: string[]) {
    const value = p.get(key);
    return value && choices.includes(value) ? value : null;
  }
  const signal = {
    eventId: crypto.randomUUID(),
    kind,
    homeId: current(),
    seconds,
    ...(kind === "search"
      ? {
          city: option("city", ["Vijayawada", "Rajahmundry"]),
          locality: option("locality", [
            "Patamata",
            "Benz Circle",
            "Poranki",
            "Danavaipeta",
            "Morampudi",
            "Prakash Nagar",
          ]),
          type: option("kind", ["House", "Apartment", "Villa"]),
          beds: Number(p.get("beds")),
          max: Number(p.get("max")),
        }
      : {}),
  };
  void eventApi("record", signal).catch(() => {});
}
export function Consent() {
  const [choice, set] = useState("loading");
  const [open, show] = useState(false);
  const [busy, wait] = useState(false);
  const [message, say] = useState("");
  useEffect(() => {
    const load = () => {
      const value = localStorage.getItem(pref) || "";
      set(value);
      show(value === "" || value === "pending");
    };
    load();
    window.addEventListener("storage", load);
    window.addEventListener("grant-expired", load);
    return () => {
      window.removeEventListener("storage", load);
      window.removeEventListener("grant-expired", load);
    };
  }, []);
  useEffect(() => {
    if (choice !== "yes") return;
    let last = Date.now(),
      start = last,
      ms = 0;
    function view() {
      record(current() ? "view" : location.search ? "search" : "home");
    }
    view();
    function tick() {
      const now = Date.now();
      if (
        !document.hidden &&
        document.hasFocus() &&
        now - last < 30000 &&
        now - start < 2500
      )
        ms += now - start;
      start = now;
      if (ms >= 10000) flush();
    }
    function flush() {
      const seconds = Math.floor(ms / 1000);
      ms -= seconds * 1000;
      if (seconds) record("active", seconds);
    }
    function touch() {
      last = Date.now();
    }
    function visibility() {
      start = Date.now();
      if (document.hidden) flush();
      else touch();
    }
    function restore(e: PageTransitionEvent) {
      if (e.persisted) {
        touch();
        view();
      }
    }
    const id = setInterval(tick, 1000);
    const actions = ["pointerdown", "pointermove", "keydown", "scroll"];
    actions.forEach((k) => window.addEventListener(k, touch));
    document.addEventListener("visibilitychange", visibility);
    window.addEventListener("pagehide", flush);
    window.addEventListener("pageshow", restore);
    return () => {
      clearInterval(id);
      actions.forEach((k) => window.removeEventListener(k, touch));
      document.removeEventListener("visibilitychange", visibility);
      window.removeEventListener("pagehide", flush);
      window.removeEventListener("pageshow", restore);
    };
  }, [choice]);
  async function save(yes: boolean) {
    wait(true);
    say("");
    function change(value: string) {
      localStorage.setItem(pref, value);
      set(value);
      window.dispatchEvent(new Event("consent"));
    }
    try {
      if (yes) await eventApi("allow");
      else if (choice === "yes" || choice === "pending") {
        change("pending");
        await eventApi("withdraw");
      }
      change(yes ? "yes" : "no");
      show(false);
    } catch {
      say(
        yes
          ? "Analytics unavailable. You can decline and continue."
          : "Collection stopped locally. Retry withdrawal when online to unlink the session.",
      );
    } finally {
      wait(false);
    }
  }
  return (
    <>
      <button className="text" onClick={() => show(true)}>
        Privacy choices
      </button>
      {open && (
        <aside className="privacy" aria-label="Analytics choices">
          <div>
            <strong>Help us understand property interest</strong>
            <p>
              Allow this browser’s pages, filters and active time to appear in
              the staff dashboard for up to 30 days. Linking a session to an
              enquiry is optional. Change this choice anytime.
            </p>
            {message && <p role="alert">{message}</p>}
          </div>
          <button className="text" disabled={busy} onClick={() => save(false)}>
            {choice === "pending"
              ? "Retry withdrawal"
              : choice === "yes"
                ? "Withdraw"
                : "Decline"}
          </button>
          {choice !== "pending" && (
            <button
              disabled={busy}
              onClick={() => (choice === "yes" ? show(false) : save(true))}
            >
              {choice === "yes" ? "Keep current" : "Accept"}
            </button>
          )}
        </aside>
      )}
    </>
  );
}
