import type { RouteLocationNormalized } from 'vue-router'
import { api, type UserRole } from '@/api'
import { i18n } from '@/i18n'
import { session } from '@/session'

// A scan or an issue always stays in its project, so the project they belong to is kept once read.
const projectOfScan = new Map<string, string>()
const projectOfIssue = new Map<number, string>()

/**
 * The signed-in user's role in the project a page is about, for pages of a project, a scan or an issue; null on other
 * pages and for owners and administrators, whose role is the same in every project. In a team's project it is what
 * their team role stands for. A page that cannot be read is left to report that itself.
 */
export async function projectRoleFor(to: RouteLocationNormalized): Promise<UserRole | null> {
  const role = session.user?.role
  if (!role || role === 'admin' || role === 'owner') {
    return null
  }

  try {
    const projectId = await projectIdFor(to)
    return projectId ? ((await api.getProject(projectId)).role ?? null) : null
  } catch {
    return null
  }
}

async function projectIdFor(to: RouteLocationNormalized): Promise<string | null> {
  const id = typeof to.params.id === 'string' ? to.params.id : null
  if (to.path.startsWith('/projects/') && id) {
    return id
  }

  if (to.path.startsWith('/scans/') && id) {
    let projectId = projectOfScan.get(id)
    if (!projectId) {
      projectId = (await api.getScan(id)).summary.projectId
      projectOfScan.set(id, projectId)
    }
    return projectId
  }

  const issueId = typeof to.params.issueId === 'string' ? Number(to.params.issueId) : NaN
  if (to.name === 'issue' && Number.isInteger(issueId)) {
    let projectId = projectOfIssue.get(issueId)
    if (!projectId) {
      projectId = (await api.getIssue(issueId, {}, i18n.global.locale.value)).projectId
      projectOfIssue.set(issueId, projectId)
    }
    return projectId
  }

  return null
}
