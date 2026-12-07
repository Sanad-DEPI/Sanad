import type { Translations } from './types'

export const en: Translations = {
  meta: {
    title: 'SANAD | Donations and aid platform',
    description: 'SANAD is a smart aid and charity management platform',
  },
  brand: {
    name: 'SANAD',
    mark: 'S',
    tagline: 'Smart Aid & Charity Management Platform',
  },
  currency: {
    egp: 'EGP',
  },
  units: {
    minutes: 'minutes',
  },
  language: {
    switchTo: 'Switch to Arabic',
    switchLabel: 'العربية',
  },
  nav: {
    main: 'Main navigation',
    menu: 'Menu',
    close: 'Close',
    overlay: 'Site menu',
    home: 'Home',
    donate: 'Donate',
    manager: 'Manager',
    guest: 'Guest',
  },
  donationStatus: {
    pending: 'Pending',
    succeeded: 'Succeeded',
    failed: 'Failed',
    refunded: 'Refunded',
  },
  home: {
    hero: {
      title: 'Donate to families in need and track every donation',
      lead: 'Choose a category, pay through a secure gateway, and review each donation from your account.',
      fact: 'Donations start from {amount}',
      primaryAction: 'Donate now',
      secondaryAction: 'See how it works',
      scroll: 'Scroll down',
    },
    how: {
      label: 'Steps',
      title: 'How donating works',
      intro: 'Three steps, from choosing a category to following its status.',
      stepOneTitle: 'Choose a category',
      stepOneText: 'General fund, education or health. You never pick a family, and beneficiary identities stay hidden from donors.',
      stepTwoTitle: 'Pay securely',
      stepTwoText: "You finish payment on the payment gateway's own page. Your card details never reach SANAD's servers.",
      stepThreeTitle: 'Follow your donation',
      stepThreeText: 'Find every donation, its status and its date on the My donations page.',
    },
    categories: {
      label: 'Categories',
      title: 'Donation categories',
      intro: 'The general fund serves every case, and each other category covers one kind of need.',
      generalTitle: 'General fund',
      generalText: 'Allocated to the highest-priority cases after they are verified.',
      generalAction: 'Donate to the general fund',
      educationTitle: 'Education',
      educationText: 'Supports the education needs of registered families.',
      educationAction: 'Donate to education',
      healthTitle: 'Health',
      healthText: 'Supports the health needs of registered families.',
      healthAction: 'Donate to health',
    },
    rules: {
      label: 'Rules',
      title: 'Donation rules',
      min: 'Smallest donation',
      max: 'Largest donation',
      expiry: 'Time to complete payment',
      note: 'If a service fee applies, you see it before you pay.',
    },
    close: {
      title: 'Your first donation',
      text: 'Choose a category, set the amount and finish payment.',
      action: 'Donate now',
    },
  },
}
