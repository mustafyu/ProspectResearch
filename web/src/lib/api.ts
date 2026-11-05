// Talks to our C# web API (src/ProspectResearch.Api).
// The types below mirror the API's JSON shapes in src/ProspectResearch.Api/Contracts/ApiContracts.cs.
// If you change one side, change the other too.

// All requests go to this website's own /api/... addresses, which Next.js forwards to the C# API
// (see "rewrites" in next.config.ts). So the address is empty: "/api/searches" means "on this same site".
// That keeps the login cookie working without any extra setup.
const API_URL = "";

// ---- JSON shapes ----

export type Municipality = { number: string; name: string };

export type StartSearchRequest = {
  municipalityNumber: string;
  minEmployees: number;
  maxEmployees: number | null; // null = no upper limit
  maxResults: number;
  productDescription: string;
  industryCodes?: string[]; // e.g. ["41"]; left out = contractors (41 + 42), which is what the website does
  language: "no" | "en"; // the language the AI writes its reasons in: the page's language
};

export type SearchStatus = "queued" | "running" | "completed" | "failed";

// "step" is a code like "contactInfo" that the website translates; "stage" is the same in English.
export type SearchProgress = { step: string; stage: string; done: number; total: number };

export type SearchStatusResponse = {
  searchId: string;
  status: SearchStatus;
  progress: SearchProgress;
  error: string | null; // a message for the user when status is "failed"
  result: SearchResult | null; // only when status is "completed"
};

// One row in "My searches", newest first. Mirrors SearchSummaryDto in ApiContracts.cs.
export type SearchSummary = {
  searchId: string;
  createdAt: string; // UTC time as text, e.g. "2026-10-21T09:30:00.123Z"
  status: SearchStatus;
  municipalityNumber: string;
  municipalityName: string; // e.g. "OSLO"; "" if the API couldn't load the municipality list
  productDescription: string; // "" = searched without AI
  prospectCount: number;
};

export type SearchResult = {
  prospects: Prospect[]; // best first
  warnings: string[];
  coverage: Coverage;
  ai: AiUsage | null; // null if the AI ranking didn't run
};

export type Coverage = {
  total: number;
  withContactPerson: number;
  withWebsite: number;
  websitesFoundOnWeb: number;
  withEmail: number;
  withRevenue: number;
};

export type AiUsage = {
  model: string;
  inputTokens: number;
  outputTokens: number;
  estimatedCostUsd: number;
};

export type Confidence = "high" | "medium" | "low" | "";

export type Prospect = {
  rank: number;
  orgNumber: string;
  name: string;
  score: number;
  confidence: Confidence; // "" if the AI ranking didn't run
  goodFit: boolean | null; // null if the AI ranking didn't run
  industryCode: string;
  industryDescription: string;
  employeeCount: number;
  foundedYear: number | null;
  address: string;
  municipality: string;
  contact: Contact;
  accounts: Accounts | null;
  reasons: Reason[];
  signals: Signal[];
  links: Links;
};

export type Contact = {
  name: string;
  role: string;
  roleUpdatedYear: number | null;
  email: string;
  emailSource: string;
  website: string;
  websiteSource: string;
};

export type Accounts = {
  year: number;
  revenue: number | null;
  previousRevenue: number | null;
  growthPercent: number | null;
  profit: number | null;
};

export type Reason = { text: string; sources: string[] };

// One fact about a company. Mirrors SignalDto in ApiContracts.cs. Build the text from code + values
// (in the page's language); use "text" (English) when code is "" (searches saved before facts had codes).
export type Signal = {
  text: string;
  points: number;
  source: string;
  kind: "fit" | "timing" | "reach" | "risk" | "";
  code: string; // e.g. "growth.fast"
  values: Record<string, string>; // e.g. { percent: "25", fromYear: "2024", toYear: "2025" }
  date: string | null; // e.g. "2025-12-31"
  url: string | null; // a page where the fact can be checked
  reliability: "confirmed" | "registry" | "outdated" | "";
};

export type Links = { brreg: string; linkedIn: string; website: string | null };

// ---- Errors ----

// Thrown by every function below, with a message that can be shown to the user as it is.
// "status" is the HTTP status code (e.g. 404), or undefined if the server couldn't be reached at all.
// "codes" are the API's error codes (e.g. ["invalidCredentials"]), so a page can show its own translated text.
export class ApiError extends Error {
  readonly status?: number;
  readonly codes: string[];

  constructor(message: string, status?: number, codes: string[] = []) {
    super(message);
    this.status = status;
    this.codes = codes;
  }
}

// Our API sends errors as "problem details" JSON: { "title": ..., "detail": "the message", "status": 400 },
// and the login endpoints add a list of codes: { ..., "codes": ["invalidCredentials"] }.
type ProblemDetails = { detail?: string; title?: string; codes?: string[] };

const UNREACHABLE = "Couldn't reach the server. Is the API running?";

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${API_URL}${path}`, init);
  } catch {
    // fetch only throws when it can't reach the website's server at all.
    throw new ApiError(UNREACHABLE);
  }

  if (!response.ok) {
    const problem = (await response.json().catch(() => null)) as ProblemDetails | null;

    // A server error without our JSON usually means the website couldn't forward the request,
    // because the C# API isn't running.
    if (problem === null && response.status >= 500) {
      throw new ApiError(UNREACHABLE, response.status);
    }

    throw new ApiError(
      problem?.detail ?? problem?.title ?? `The server answered with an error (${response.status}).`,
      response.status,
      problem?.codes ?? [],
    );
  }

  // 204 = "done, nothing to send back" (e.g. logging out): there's no JSON to read.
  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

// ---- Logging in ----

// Who is logged in. Mirrors MeResponse in src/ProspectResearch.Api/Contracts/AuthContracts.cs.
export type Me = { email: string; name: string; isAdmin: boolean };

/**
 * Logs in. On success the API sets the login cookie, and the browser sends it with every later
 * request by itself. On failure it throws an ApiError with codes such as "invalidCredentials"
 * or "lockedOut", or status 429 after too many attempts.
 */
export function login(email: string, password: string): Promise<Me> {
  return request<Me>("/api/auth/login", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ email, password }),
  });
}

/**
 * Creates an account with an invite code, and logs the new user in (the API sets the login cookie).
 * On failure it throws an ApiError with codes, e.g. "invalidInvite", "inviteUsed", "inviteExpired",
 * "nameRequired", or Identity's "PasswordTooShort", "InvalidEmail", "DuplicateEmail"; or status 429.
 */
export function register(inviteCode: string, email: string, name: string, password: string): Promise<Me> {
  return request<Me>("/api/auth/register", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ inviteCode, email, name, password }),
  });
}

/** Logs out: the API tells the browser to delete the login cookie. */
export function logout(): Promise<void> {
  return request<void>("/api/auth/logout", { method: "POST" });
}

// ---- The settings page ----

/**
 * Changes the logged-in user's password. On failure it throws an ApiError with codes such as
 * "PasswordMismatch" (wrong current password) or "PasswordTooShort"; or status 429 after too many attempts.
 */
export function changePassword(currentPassword: string, newPassword: string): Promise<void> {
  return request<void>("/api/account/password", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ currentPassword, newPassword }),
  });
}

/**
 * Deletes the logged-in user's account and all their searches, then logs them out (the API deletes the cookie).
 * The password confirms it. On failure: ApiError with code "PasswordMismatch", or status 429.
 */
export function deleteAccount(password: string): Promise<void> {
  return request<void>("/api/account/delete", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ password }),
  });
}

/** Who is logged in, or null if nobody is (the API answers 401 then). */
export async function getMe(): Promise<Me | null> {
  try {
    return await request<Me>("/api/auth/me", { cache: "no-store" });
  } catch (e) {
    if (e instanceof ApiError && e.status === 401) {
      return null;
    }
    throw e;
  }
}

// ---- The API's endpoints ----

export function getMunicipalities(): Promise<Municipality[]> {
  return request<Municipality[]>("/api/municipalities");
}

export function startSearch(body: StartSearchRequest): Promise<{ searchId: string }> {
  return request<{ searchId: string }>("/api/searches", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
}

// ---- The new search (POST /api/leads) ----
// Mirrors src/ProspectResearch.Api/Contracts/LeadContracts.cs. Kinds of things come as codes this website
// translates ("openTender", "green"); facts with a source (risk reason, "Ny i området") come as Norwegian sentences.

// What a rental firm can rent out (Core's RentalCategory, in camelCase).
export const rentalCodes = ["lifts", "siteHuts", "scaffolding", "dehumidifiers", "toilets", "lightingTowers"] as const;
export type RentalCode = (typeof rentalCodes)[number];

// radiusKm null = the whole county of each depot.
export type LeadSearchRequest = {
  rents: RentalCode[];
  depots: string[];
  radiusKm: number | null;
  includeBigContractors: boolean;
};

export type LeadEventType = "openTender" | "contractWon" | "approvedProject" | "jobAd" | "newLeader" | "newCompany";
export type PlaceBasis = "none" | "source" | "buyer" | "company";
export type RiskLevel = "unknown" | "green" | "yellow" | "red";
export type HiddenReason = "outsideArea" | "placeUnknown" | "bankrupt" | "bigContractor" | "workNotRented";

// Dates come as "2026-11-14" (a day, no time).
export type LeadEvent = {
  type: LeadEventType;
  title: string;
  publishedOn: string;
  deadline: string | null;
  valueNok: number | null;
  buyerName: string;
  county: string | null;
  place: string | null;
  placeBasis: PlaceBasis;
  distanceKm: number | null;
  depot: string | null;
  newInArea: string | null;
  sources: { source: string; url: string }[];
};

// One row: a project (open tender) or a contractor; the first event is the row's main one.
export type Lead = {
  category: "openTender" | "contractWon" | "approvedProject" | "opener";
  name: string;
  orgNumber: string | null;
  risk: { level: RiskLevel; reason: string | null };
  events: LeadEvent[];
};

export type LeadSearchResponse = {
  today: string;
  depots: { name: string; municipality: string }[];
  leads: Lead[];
  hidden: { reason: HiddenReason; events: number; companies: number }[];
};

// Runs the search. Errors come as ApiError with codes (e.g. "depotNotFound") the page translates.
export function searchLeads(body: LeadSearchRequest): Promise<LeadSearchResponse> {
  return request<LeadSearchResponse>("/api/leads", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
}

// How many AI searches the user has used this month. Mirrors UsageDto in ApiContracts.cs.
export type Usage = {
  aiSearchesUsed: number;
  aiSearchLimit: number | null; // null = no limit (admins)
  resetsAt: string; // UTC time when the count starts again (midnight on the 1st, Norwegian time)
};

/** The user's AI searches this month and their limit. */
export function getUsage(): Promise<Usage> {
  return request<Usage>("/api/searches/usage", { cache: "no-store" });
}

/** The user's own searches, newest first (the API sends at most 100). */
export function listSearches(): Promise<SearchSummary[]> {
  return request<SearchSummary[]>("/api/searches", { cache: "no-store" });
}

export async function getSearch(searchId: string): Promise<SearchStatusResponse> {
  try {
    // "no-store": always ask the server, never reuse an old answer (we poll this every second).
    return await request<SearchStatusResponse>(`/api/searches/${searchId}`, { cache: "no-store" });
  } catch (e) {
    // 404: no such search, or it's someone else's (the API answers the same for both, on purpose).
    if (e instanceof ApiError && e.status === 404) {
      throw new ApiError("This search wasn't found.", 404);
    }
    throw e;
  }
}

// Plain links: the browser downloads these files by itself.
export function excelDownloadUrl(searchId: string): string {
  return `${API_URL}/api/searches/${searchId}/excel`;
}

export function csvDownloadUrl(searchId: string): string {
  return `${API_URL}/api/searches/${searchId}/csv`;
}

// Turns any caught error into a message for the user.
export function errorMessage(error: unknown): string {
  return error instanceof Error ? error.message : "Something went wrong.";
}

// True if the API said "401: you're not logged in". The searches need a login, so this happens when the
// login cookie has run out, or the user logged out in another tab. Pages show their own translated text then.
export function isNotLoggedIn(error: unknown): boolean {
  return error instanceof ApiError && error.status === 401;
}

// True if the API refused to start a search with AI because this month's AI searches are used up.
export function isAiLimitReached(error: unknown): boolean {
  return error instanceof ApiError && error.codes.includes("monthlyLimitReached");
}

// True if the API refused to start a search because the user already has too many waiting or running.
export function isTooManyActiveSearches(error: unknown): boolean {
  return error instanceof ApiError && error.codes.includes("tooManyActiveSearches");
}

// True if the API said "404: not found", e.g. a search that doesn't exist or belongs to someone else.
export function isNotFound(error: unknown): boolean {
  return error instanceof ApiError && error.status === 404;
}
