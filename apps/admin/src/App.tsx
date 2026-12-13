import { useState, useEffect, FormEvent } from "react";
import { call, session } from "./http";
import "./style.css";
export default function App() {
  const [signed, sign] = useState<boolean | null>(null),
    [error, say] = useState("");
  useEffect(() => {
    const check = () =>
      session()
        .then(sign)
        .catch(() => {
          sign(false);
          say("Start the marketplace API and reload.");
        });
    const expired = () => {
      sign(false);
      void check();
    };
    void check();
    window.addEventListener("expired", expired);
    const timer = setInterval(check, 30000);
    return () => {
      clearInterval(timer);
      window.removeEventListener("expired", expired);
    };
  }, []);
  async function login(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    say("");
    const password = new FormData(e.currentTarget).get("password");
    try {
      await session();
      await call("login", "POST", { password });
      sign(await session());
    } catch (e) {
      say((e as Error).message);
    }
  }
  async function logout() {
    try {
      await call("logout", "POST");
      sign(false);
      say("");
      await session();
    } catch {
      say("Sign-out failed. Retry.");
    }
  }
  return (
    <>
      <header>
        <strong>Logili</strong> / Staff{" "}
        {signed && <button onClick={logout}>Sign out</button>}
      </header>
      {error && <p role="alert">{error}</p>}
      {signed === null ? (
        <p>Checking session…</p>
      ) : !signed ? (
        <form className="login" onSubmit={login}>
          <small>Local demonstration</small>
          <h1>Staff sign-in</h1>
          <label>
            Operator password
            <input
              name="password"
              type="password"
              autoComplete="current-password"
              required
            />
          </label>
          <button>Sign in →</button>
        </form>
      ) : (
        <main>Signed in as local operator.</main>
      )}
    </>
  );
}
