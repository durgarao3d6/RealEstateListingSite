import { useState, useEffect, FormEvent } from "react";
import { call } from "./http";
type Tick = {
  kind: string;
  homeId?: number;
  seconds: number;
  seen: string;
  detail: string;
};
type Journey = {
  id: string;
  started: string;
  lastSeen: string;
  returningBrowser: boolean;
  seconds: number;
  events: Tick[];
};
type Lead = {
  id: string;
  homeId: number;
  created: string;
  title: string;
  city: string;
  locality: string;
  buyer: string;
  contact: string;
  permission: boolean;
  grade: string;
  reason: string;
  stage: string;
  note: string;
  history?: Journey;
};
type Inbox = { total: number; items: Lead[]; hasMore: boolean };
const stamp = (s: string) =>
  new Date(s + "Z").toLocaleString("en-IN", {
    dateStyle: "medium",
    timeStyle: "medium",
  });
function Timeline({ journey }: { journey: Journey }) {
  const totals = new Map<number, number>();
  journey.events.forEach((e) => {
    if (e.homeId) totals.set(e.homeId, (totals.get(e.homeId) || 0) + e.seconds);
  });
  return (
    <section>
      <h2>Session timeline</h2>
      <p>
        {journey.returningBrowser ? "Returning browser" : "New browser"} ·{" "}
        {journey.seconds}s active
      </p>
      <p>Last observed {stamp(journey.lastSeen)}</p>
      {Array.from(totals).map(([id, s]) => (
        <div key={id}>
          Property #{id} · {s}s active
        </div>
      ))}
      <ol>
        {journey.events.map((e, i) => (
          <li key={i}>
            <time>{stamp(e.seen)}</time>
            <b>{e.kind}</b> {e.homeId ? "#" + e.homeId : ""} {e.detail}{" "}
            {e.seconds ? e.seconds + "s" : ""}
          </li>
        ))}
      </ol>
      {journey.events.length >= 500 && <p>Showing first 500 events.</p>}
    </section>
  );
}
function Editor({ row, onSaved }: { row: Lead; onSaved: () => void }) {
  const [saving, wait] = useState(false),
    [error, say] = useState("");
  async function save(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = new FormData(e.currentTarget);
    wait(true);
    try {
      await call("inbox/" + row.id, "PUT", {
        stage: form.get("stage"),
        note: form.get("note"),
      });
      onSaved();
    } catch {
      say("Unable to save. Retry.");
    } finally {
      wait(false);
    }
  }
  return (
    <article>
      <small>Unverified · {row.id.slice(0, 8)}</small>
      <h2>{row.buyer}</h2>
      <p>
        {row.contact} · {row.permission ? "Response permitted" : "No outreach"}
      </p>
      <h3>
        #{row.homeId} {row.title}
      </h3>
      <p>
        {row.locality}, {row.city}
      </p>
      <p>
        <b>{row.grade}</b> · {row.reason}
      </p>
      <form onSubmit={save}>
        <label>
          Follow-up status
          <select name="stage" defaultValue={row.stage}>
            <option>New</option>
            <option>Reviewing</option>
            <option>Closed</option>
          </select>
        </label>
        <label>
          Internal note
          <textarea
            name="note"
            maxLength={1000}
            rows={3}
            defaultValue={row.note}
          />
        </label>
        <button disabled={saving}>Save changes</button>
        {error && <p role="alert">{error}</p>}
      </form>
      {row.history && <Timeline journey={row.history} />}
    </article>
  );
}
export default function Desk() {
  const [inbox, list] = useState<Inbox>(),
    [sessions, track] = useState<Journey[]>(),
    [tab, view] = useState("Enquiries"),
    [page, go] = useState(0),
    [version, reload] = useState(0),
    [selected, pick] = useState(""),
    [detail, inspect] = useState<Journey>(),
    [message, say] = useState(""),
    [loading, wait] = useState(true);
  function refresh() {
    reload((n) => n + 1);
  }
  useEffect(() => {
    let stale = false;
    wait(true);
    list(undefined);
    track(undefined);
    inspect(undefined);
    Promise.allSettled([
      call<Inbox>("inbox?page=" + page),
      call<Journey[]>("sessions"),
    ]).then(([a, b]) => {
      if (stale) return;
      if (a.status === "fulfilled") list(a.value);
      if (b.status === "fulfilled") track(b.value);
      wait(false);
    });
    return () => {
      stale = true;
    };
  }, [page, version]);
  const row = inbox?.items.find((r) => r.id === selected) ?? inbox?.items[0];
  const id = sessions?.find((s) => s.id === selected)?.id ?? sessions?.[0]?.id;
  useEffect(() => {
    let stale = false;
    inspect(undefined);
    if (id && tab === "Sessions")
      call<Journey[]>("sessions?id=" + id)
        .then((rows) => {
          if (!stale) inspect(rows[0]);
        })
        .catch(() => {
          if (!stale) say("Unable to load this journey. Refresh to retry.");
        });
    return () => {
      stale = true;
    };
  }, [id, tab, version]);
  return (
    <main>
      <div className="bar">
        <h1>Sales desk</h1>
        <button
          onClick={() => {
            say("");
            refresh();
          }}
        >
          Refresh
        </button>
      </div>
      <nav>
        {["Enquiries", "Sessions"].map((t, i) => (
          <button
            key={t}
            aria-pressed={tab === t}
            onClick={() => {
              view(t);
              pick("");
              say("");
            }}
          >
            {t} · {i === 0 ? (inbox?.total ?? "—") : (sessions?.length ?? "—")}
          </button>
        ))}
      </nav>
      {message && <p role="status">{message}</p>}
      {loading ? (
        <p>Loading…</p>
      ) : (
        <>
          {!sessions && <p>Analytics unavailable. Refresh to retry.</p>}
          {tab === "Enquiries" ? (
            !inbox ? (
              <p>Inbox unavailable. Refresh to retry.</p>
            ) : (
              <div className="desk">
                <aside>
                  {!inbox.items.length && <p>No enquiries yet.</p>}
                  {inbox.items.map((r) => (
                    <button
                      key={r.id}
                      aria-pressed={row?.id === r.id}
                      onClick={() => {
                        pick(r.id);
                        say("");
                      }}
                    >
                      <strong>
                        {r.buyer} · {r.grade}
                      </strong>
                      {r.title} · {r.stage}
                      <time>{stamp(r.created)}</time>
                    </button>
                  ))}
                  {page > 0 && (
                    <button onClick={() => go(page - 1)}>Previous</button>
                  )}
                  {inbox.hasMore && (
                    <button onClick={() => go(page + 1)}>Next</button>
                  )}
                </aside>
                {row && (
                  <Editor
                    key={row.id}
                    row={row}
                    onSaved={() => {
                      say("Changes saved");
                      refresh();
                    }}
                  />
                )}
              </div>
            )
          ) : (
            <div className="desk">
              <aside>
                <p>Latest 100 consenting sessions</p>
                {sessions?.length === 0 && <p>No sessions yet.</p>}
                {sessions?.map((s) => (
                  <button
                    key={s.id}
                    aria-pressed={id === s.id}
                    onClick={() => pick(s.id)}
                  >
                    <strong>
                      {s.returningBrowser ? "Returning" : "New"} ·{" "}
                      {s.id.slice(0, 8)}
                    </strong>
                    {s.seconds}s active<time>{stamp(s.started)}</time>
                  </button>
                ))}
              </aside>
              {detail && <Timeline journey={detail} />}
            </div>
          )}
        </>
      )}
    </main>
  );
}
