import type {
  Audit,
  ChecklistAnswer,
  ChecklistCriterionStatus,
  ChecklistQuestionKind,
  QuestionResult,
  ReviewMember,
  ReviewQuestion,
  ReviewTest,
  TurkeyReview,
} from '@/api'

/** What the fake stores of a review: answers by question, the commission and the tests. */
export interface StoredReview {
  answers: Record<number, { answer: ChecklistAnswer | null; note: string | null; evidence: string | null }>
  commission: ReviewMember[]
  tests: ReviewTest[]
}

export function emptyReview(): StoredReview {
  return { answers: {}, commission: [], tests: [] }
}

const wcag = [
  '1.1.1', '1.2.1', '1.2.2', '1.2.3', '1.3.1', '1.3.2', '1.3.3', '1.4.1', '1.4.2', '2.1.1', '2.1.2', '2.1.4', '2.2.1', '2.2.2', '2.3.1',
  '2.4.1', '2.4.2', '2.4.3', '2.4.4', '2.5.1', '2.5.2', '2.5.3', '2.5.4', '3.1.1', '3.2.1', '3.2.2', '3.2.6', '3.3.1', '3.3.2', '3.3.7', '4.1.2',
]

interface FakeQuestion {
  number: number
  criterion: number
  kind: ChecklistQuestionKind
  summary: string
  branch: { on: 'yes' | 'no'; to: number } | null
  exception: boolean
}

/**
 * A small checklist with the shape of the real one: criterion 1 opens with a precondition that skips its second
 * question on "no", criterion 25 asks about an unwanted situation, every other criterion has one required question.
 */
export const fakeQuestions: FakeQuestion[] = (() => {
  const questions: FakeQuestion[] = [
    { number: 1, criterion: 1, kind: 'precondition', summary: '{Yer} metin dışı içerik var mı?', branch: { on: 'no', to: 3 }, exception: false },
    { number: 2, criterion: 1, kind: 'required', summary: 'Metin dışı içeriğin metin alternatifi var mı?', branch: null, exception: false },
  ]
  for (let criterion = 2; criterion <= 31; criterion++) {
    questions.push({
      number: questions.length + 1,
      criterion,
      kind: criterion === 25 ? 'unwanted' : 'required',
      summary: criterion === 25 ? 'Odaklanmak bağlam değişikliğine yol açıyor mu?' : `Ölçüt ${criterion} karşılanıyor mu?`,
      branch: null,
      exception: criterion === 13,
    })
  }
  return questions
})()

function result(kind: ChecklistQuestionKind, answer: ChecklistAnswer | null): QuestionResult {
  if (answer === null) return 'unanswered'
  if (answer === 'notApplicable') return 'notApplicable'
  if (kind === 'precondition') return 'answered'
  if (kind === 'required') return answer === 'yes' ? 'met' : 'notMet'
  return answer === 'no' ? 'met' : 'notMet'
}

function status(results: QuestionResult[]): ChecklistCriterionStatus {
  if (results.includes('notMet')) return 'notMet'
  if (results.includes('unanswered')) return 'open'
  if (results.includes('met')) return 'met'
  return 'notApplicable'
}

/** The review of an audit as the API answers it, worked out like the server does. */
export function fakeReview(audit: Audit, stored: StoredReview): TurkeyReview {
  let skipUntil = 0
  const questions: (ReviewQuestion & { criterion: number })[] = fakeQuestions.map((question) => {
    const given = stored.answers[question.number]
    const answer = given?.answer ?? null
    let outcome: QuestionResult
    if (question.number < skipUntil) {
      outcome = 'skipped'
    } else {
      if (question.branch && (answer === question.branch.on || (answer === 'notApplicable' && question.kind === 'precondition'))) {
        skipUntil = Math.max(skipUntil, question.branch.to)
      }
      outcome = result(question.kind, answer)
    }
    return {
      number: question.number,
      criterion: question.criterion,
      kind: question.kind,
      text: question.summary.replace('{Yer}', audit.platform === 'mobile' ? 'Mobil uygulamada' : 'Web sayfasında'),
      branch: question.branch,
      exception: question.exception,
      answer,
      result: outcome,
      note: given?.note ?? null,
      evidence: given?.evidence ?? null,
      updatedAt: given ? '2026-12-04T12:00:00Z' : null,
    }
  })
  const criteria = wcag.map((number, index) => {
    const own = questions.filter((question) => question.criterion === index + 1)
    return {
      number: index + 1,
      principle: Number(number[0]),
      wcag: number,
      name: index === 0 ? 'Metin Dışı İçerik' : `Ölçüt ${number}`,
      understandingUrl: `https://www.w3.org/WAI/WCAG22/Understanding/${number}`,
      status: status(own.map((question) => question.result)),
      automated: index === 0 ? ('violations' as const) : ('notCovered' as const),
      violations: index === 0 ? 2 : 0,
      needsReview: 0,
      questions: own.map(({ criterion: _, ...question }) => question),
    }
  })
  const tested = new Set(stored.tests.filter((test) => test.stage === 'user').map((test) => test.disabilityGroup))
  const stages = new Set(stored.tests.map((test) => test.stage))
  return {
    auditId: audit.id,
    projectId: audit.projectId,
    projectName: 'Example site',
    siteUrl: 'https://example.com/',
    auditName: audit.name,
    date: audit.date,
    auditor: audit.auditor,
    institution: audit.institution,
    platform: audit.platform,
    auditStatus: audit.status,
    lockedAt: audit.lockedAt,
    scanId: null,
    scanCreatedAt: null,
    source: {
      version: 'V2.2.30.01',
      title: 'Web Siteleri ve Mobil Uygulamaların Erişilebilirliği Kontrol Listesi – A Seviyesi',
      publisher: 'T.C. Aile ve Sosyal Hizmetler Bakanlığı',
      sourceUrl: 'https://www.aile.gov.tr/media/325317/kontrol_listesi_a_seviyesi_web_siteleri_ve_mobil_uygulamalar.pdf',
      documentDate: '2026-06-03',
      accessedOn: '2026-12-04',
    },
    summary: {
      criteria: criteria.length,
      met: criteria.filter((c) => c.status === 'met').length,
      notMet: criteria.filter((c) => c.status === 'notMet').length,
      notApplicable: criteria.filter((c) => c.status === 'notApplicable').length,
      open: criteria.filter((c) => c.status === 'open').length,
      questions: questions.length,
      unanswered: questions.filter((q) => q.result === 'unanswered').length,
      questionsNotMet: questions.filter((q) => q.result === 'notMet').length,
    },
    criteria,
    commission: stored.commission,
    tests: stored.tests,
    pages: audit.sample.pages.map((page) => ({ url: page.url, title: page.title, pageType: page.pageType })),
    checks: {
      commissionWarnings: [
        ...(stored.commission.length < 3 ? (['tooFewMembers'] as const) : []),
        ...(stored.commission.some((member) => member.webMobileUnit) ? [] : (['noWebMobileUnit'] as const)),
      ],
      missingGroups: (['visual', 'hearing', 'physical'] as const).filter((group) => !tested.has(group)),
      missingStages: (['automated', 'manual', 'user'] as const).filter((stage) => !stages.has(stage)),
    },
  }
}
