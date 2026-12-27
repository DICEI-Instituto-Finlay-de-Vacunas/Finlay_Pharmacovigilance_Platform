/** Where the work of each role begins: the first screen after signing in. */
export const START = {
  Admin: '/unassigned-reports',
  MedicalReviewer: '/assigned-reports',
  SectionResponsible: '/manage-reports',
} as const;
