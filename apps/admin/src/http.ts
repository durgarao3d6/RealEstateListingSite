let csrf = "";
export async function call<T>(
  path: string,
  method = "GET",
  body?: object,
): Promise<T> {
  const r = await fetch("/staff-api/" + path, {
    method,
    cache: "no-store",
    headers: { "X-CSRF": csrf, "Content-Type": "application/json" },
    body: body ? JSON.stringify(body) : undefined,
  });
  if (r.status === 401 && path !== "login")
    window.dispatchEvent(new Event("expired"));
  if (!r.ok)
    throw Error(
      r.status === 429
        ? "Too many attempts. Try again in one minute."
        : r.status === 401
          ? "Sign-in failed."
          : "Request failed. Check the service and retry.",
    );
  return r.status === 204 ? (undefined as T) : await r.json();
}
export async function session() {
  const data = await call<{ signedIn: boolean; token: string }>("session");
  csrf = data.token;
  return data.signedIn;
}
