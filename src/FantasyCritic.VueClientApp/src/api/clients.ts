import {
  AccountClient,
  AccountManageClient,
  ActionRunnerClient,
  AdminClient,
  ApiException,
  CombinedDataClient,
  ConferenceClient,
  FactCheckerClient,
  GameClient,
  GeneralClient,
  JobManagerClient,
  LeagueClient,
  LeagueManagerClient,
  RoyaleClient,
  RoyaleGroupClient
} from './generated/FantasyCriticClients';

export { ApiException, RecentMasterGameChangeMode, RoyalePossibleMasterGamesReleaseFilter, SupportUserSearchKind } from './generated/FantasyCriticClients';
export type * from './generated/FantasyCriticClients';

const noAnswerStatus = 0;

const http = {
  async fetch(url: RequestInfo, init?: RequestInit): Promise<Response> {
    try {
      return await window.fetch(url, {
        credentials: 'include',
        ...init
      });
    } catch (error) {
      // No connection, or no answer. Fetch throws a TypeError, as a bug would, so callers couldn't tell the two apart.
      throw new ApiException(String(error), noAnswerStatus, '', {}, null);
    }
  }
};

const antiforgeryHeaderName = 'X-XSRF-TOKEN';
let antiforgeryToken: Promise<string> | null = null;

// The Manage Account API wants an antiforgery token in a header on everything but a GET. The token belongs to the
// signed-in user, and signing in or out reloads the page, so one fetch lasts the page's life. A failed fetch is retried.
// External Logins puts it in its form, as linking a login is a real form post.
export function getAntiforgeryToken(): Promise<string> {
  if (!antiforgeryToken) {
    antiforgeryToken = new AccountManageClient('', http).antiforgeryToken().then(
      (answer) => answer.requestToken,
      (error) => {
        antiforgeryToken = null;
        throw error;
      }
    );
  }
  return antiforgeryToken;
}

const antiforgeryHttp = {
  async fetch(url: RequestInfo, init?: RequestInit): Promise<Response> {
    const method = (init?.method ?? 'GET').toUpperCase();
    if (method === 'GET') {
      return http.fetch(url, init);
    }

    const headers = new Headers(init?.headers);
    headers.set(antiforgeryHeaderName, await getAntiforgeryToken());
    return http.fetch(url, { ...init, headers });
  }
};

export function isNoAnswer(error: unknown): boolean {
  return error instanceof ApiException && error.status === noAnswerStatus;
}

function createClient<T>(Client: new (baseUrl?: string, fetcher?: typeof http) => T): T {
  return new Client('', http);
}

export const accountClient = createClient(AccountClient);
export const accountManageClient = new AccountManageClient('', antiforgeryHttp);
export const actionRunnerClient = createClient(ActionRunnerClient);
export const adminClient = createClient(AdminClient);
export const combinedDataClient = createClient(CombinedDataClient);
export const conferenceClient = createClient(ConferenceClient);
export const factCheckerClient = createClient(FactCheckerClient);
export const gameClient = createClient(GameClient);
export const generalClient = createClient(GeneralClient);
export const jobManagerClient = createClient(JobManagerClient);
export const leagueClient = createClient(LeagueClient);
export const leagueManagerClient = createClient(LeagueManagerClient);
export const royaleClient = createClient(RoyaleClient);
export const royaleGroupClient = createClient(RoyaleGroupClient);
