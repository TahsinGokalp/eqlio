import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import type { Team, UserRole, UserSummary } from '@/api'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { fakeApi, mountApp, project, user } from '@/test/app'

const reader: UserSummary = {
  id: '0193b0e0-0000-7000-8000-0000000000b1',
  email: 'reader@example.com',
  role: 'member',
  status: 'active',
  createdAt: '2026-12-01T10:00:00Z',
  disabledAt: null,
  invitationExpiresAt: null,
  isYou: false,
}

const arts: Team = {
  id: '0193b0e0-0000-7000-8000-000000000701',
  name: 'Faculty of Arts',
  singleSignOnGroup: 'arts-staff',
  singleSignOnRole: 'member',
  projects: 1,
  members: [{ userId: reader.id, email: reader.email, role: 'viewer', fromSingleSignOn: true, disabled: false }],
  createdAt: '2026-12-01T10:00:00Z',
}

function withTeams(teams: Team[] = [structuredClone(arts)]) {
  return fakeApi({ teams, users: [reader] })
}

describe('Teams page', () => {
  it('lists the teams with their members, roles and overview, and passes axe', async () => {
    const { wrapper } = await mountApp('/settings/teams', withTeams())

    expect(wrapper.find('h1').text()).toBe('Teams')
    const team = wrapper.find('[data-testid="team"]')
    expect(team.find('h2').text()).toBe('Faculty of Arts')
    expect(team.text()).toContain('1 project')
    expect(team.text()).toContain('single sign-on group arts-staff as Member')
    expect(team.find('[data-member="reader@example.com"]').text()).toContain('From single sign-on')
    expect((team.find('[data-testid="member-role"]').element as HTMLSelectElement).value).toBe('viewer')
    expect(wrapper.findAll('[data-testid="team-overview-row"]').map((row) => row.find('th').text())).toEqual([
      'Faculty of Arts',
      'General projects',
    ])
    expect(await axeViolations()).toEqual([])
  })

  it('creates a team and refuses a name another team has', async () => {
    const { wrapper, api } = await mountApp('/settings/teams', withTeams())

    await wrapper.find('#team-name').setValue('faculty of arts')
    await wrapper.find('[data-testid="team-create-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#team-name-error').text()).toBe('Another team already has this name.')
    expect(document.activeElement?.id).toBe('team-name')

    await wrapper.find('#team-name').setValue('Faculty of Law')
    await wrapper.find('[data-testid="team-create-form"]').trigger('submit')
    await flushPromises()
    expect(api.teams?.map((team) => team.name)).toEqual(['Faculty of Arts', 'Faculty of Law'])
    expect(wrapper.findAll('[data-testid="team"]')).toHaveLength(2)
  })

  it('adds and removes members and says why a team with projects is not deleted', async () => {
    const team: Team = { ...structuredClone(arts), members: [] }
    const { wrapper, api } = await mountApp('/settings/teams', withTeams([team]))

    expect(wrapper.text()).toContain('The team has no members yet.')
    await wrapper.find('[data-testid="member-user"]').setValue(reader.id)
    await wrapper.find('[data-testid="member-new-role"]').setValue('manager')
    await wrapper.find('[data-testid="member-add-form"]').trigger('submit')
    await flushPromises()
    expect(api.teams![0]!.members).toEqual([expect.objectContaining({ email: reader.email, role: 'manager' })])

    await wrapper.find('[data-testid="member-remove"]').trigger('click')
    await flushPromises()
    expect(api.teams![0]!.members).toEqual([])

    await wrapper.find('[data-testid="team-delete"]').trigger('click')
    await flushPromises()
    document.querySelector<HTMLButtonElement>('[data-testid="team-delete-confirm"]')!.click()
    await flushPromises()
    expect(document.body.textContent).toContain('The team still has projects.')
    expect(api.teams).toHaveLength(1)
  })

  it('is in the menu for administrators only', async () => {
    const asAdmin = await mountApp('/', fakeApi({ user: { ...user, role: 'admin' } }))
    expect(asAdmin.wrapper.find('nav[aria-label="Main"] a[href="/settings/teams"]').exists()).toBe(true)
    asAdmin.wrapper.unmount()

    const { wrapper, router } = await mountApp('/settings/teams', fakeApi({ user: { ...user, role: 'member' } }))
    expect(wrapper.find('nav[aria-label="Main"] a[href="/settings/teams"]').exists()).toBe(false)
    expect(router.currentRoute.value.name).toBe('forbidden')
  })

  it.each(['tr', 'de'] as const)('is translated into %s', async (code) => {
    const { wrapper } = await mountApp('/settings/teams', withTeams())
    setLocale(code)
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe(code === 'tr' ? 'Ekipler' : 'Teams')
    expect(await axeViolations()).toEqual([])
    setLocale('en')
  })
})

describe('Team projects', () => {
  function asTeamRole(installationRole: UserRole, projectRole: UserRole) {
    return fakeApi({
      user: { ...user, role: installationRole },
      projects: [{ ...structuredClone(project), team: { id: arts.id, name: arts.name }, role: projectRole }],
      teams: [structuredClone(arts)],
    })
  }

  it('shows a team viewer no action that changes something, whatever their installation role', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, asTeamRole('member', 'viewer'))

    expect(wrapper.find('[data-testid="project-team"]').text()).toBe('Team: Faculty of Arts')
    expect(wrapper.find('[data-testid="scan-site"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="delete-project"]').exists()).toBe(false)
  })

  it('lets a team manager change the project, but not the installation settings', async () => {
    const { wrapper, router } = await mountApp(`/projects/${project.id}`, asTeamRole('viewer', 'admin'))

    expect(wrapper.find('[data-testid="delete-project"]').exists()).toBe(true)
    expect(wrapper.find('nav[aria-label="Main"] a[href="/settings/users"]').exists()).toBe(false)

    await router.push(`/projects/${project.id}/edit`)
    await flushPromises()
    expect(router.currentRoute.value.name).toBe('project-edit')
    // Only owners and administrators move a project between teams.
    expect(wrapper.find('[data-testid="project-team"]').exists()).toBe(false)

    await router.push('/settings/mail')
    await flushPromises()
    expect(router.currentRoute.value.name).toBe('forbidden')
  })

  it("lets administrators choose a project's team", async () => {
    const { wrapper, api } = await mountApp(`/projects/${project.id}/edit`, withTeams())

    const select = wrapper.find('[data-testid="project-team"]')
    expect((select.element as HTMLSelectElement).value).toBe('none')
    await select.setValue(arts.id)
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(api.projects[0]!.team).toEqual({ id: arts.id, name: arts.name })
  })
})
