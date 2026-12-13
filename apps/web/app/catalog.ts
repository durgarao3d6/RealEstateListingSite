import { notFound } from "next/navigation";
export type Home = {
  id: number;
  title: string;
  city: string;
  locality: string;
  price: number;
  beds: number;
  kind: string;
  photo: number;
  sqft: number;
};
export const currency = (n: number) =>
  "₹" + (n >= 1e7 ? n / 1e7 + " Cr" : n / 1e5 + " lakh");
export async function catalogue<T>(path: string): Promise<T> {
  const response = await fetch(
    "http://127.0.0.1:5100/api/v1/properties" + path,
    { cache: "no-store", signal: AbortSignal.timeout(8000) },
  );
  if (response.status === 404) notFound();
  if (!response.ok) throw Error("Catalogue unavailable");
  return response.json();
}
export function filters(input: Record<string, string>) {
  const p = new URLSearchParams();
  for (const k of ["city", "locality", "beds", "kind", "max", "page"])
    if (typeof input[k] === "string" && input[k]) p.set(k, input[k]);
  return p;
}
