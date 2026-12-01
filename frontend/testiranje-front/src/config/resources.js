const enumValues = {
  potrosacTip: ['DOMACINSTVO', 'FIRMA', 'INSTITUCIJA', 'JAVNA_RASVETA'],
  tipBrojila: ['JEDNOFAZNO', 'TROFAZNO', 'PAMETNO', 'MEHANICKO', 'RASVETNO'],
  daNe: ['D', 'N'],
  kvarStatus: ['PRIJAVLJEN', 'U_OBRADI', 'OTKLONJEN', 'ZATVOREN'],
  prioritet: ['NIZAK', 'SREDNJI', 'VISOK', 'KRITICAN'],
  tipIzvora: ['RUCNO_OCITAVANJE', 'PAMETNO_BROJILO'],
  protokol: ['GSM', 'GPRS'],
}

export const resources = {
  potrosaci: {
    title: 'Potrošači', singular: 'potrošač', api: '/api/potrosaci', id: 'id',
    description: 'Domaćinstva, firme i njihovi podaci o potrošnji.',
    columns: [['id', 'ID'], ['tip', 'Tip'], ['imeIliNaziv', 'Ime ili naziv'], ['grad', 'Grad'], ['status', 'Status'], ['brojBrojila', 'Broj brojila']],
    fields: [
      ['tip', 'Tip potrošača', 'select', enumValues.potrosacTip, true], ['email', 'E-pošta', 'email'], ['telefon', 'Telefon', 'text'],
      ['adresa', 'Adresa', 'text', null, true], ['grad', 'Grad', 'text', null, true], ['status', 'Status', 'text', null, true],
      ['kategorijaTarife', 'Kategorija tarife', 'text', null, true], ['komentar', 'Komentar', 'textarea'],
      ['domacinstvo.ime', 'Ime', 'text', null, false, 'DOMACINSTVO'], ['domacinstvo.prezime', 'Prezime', 'text', null, false, 'DOMACINSTVO'],
      ['domacinstvo.jmbg', 'JMBG', 'text', null, false, 'DOMACINSTVO'], ['firma.naziv', 'Naziv firme', 'text', null, false, 'FIRMA'], ['firma.pib', 'PIB', 'text', null, false, 'FIRMA'],
    ],
  },
  brojila: {
    title: 'Brojila', singular: 'brojilo', api: '/api/brojila', id: 'serijskiBroj', description: 'Instalacija, tipovi i specifična svojstva brojila.',
    columns: [['serijskiBroj', 'Serijski broj'], ['tipoviBrojila', 'Tipovi'], ['datumInstalacije', 'Instalirano'], ['status', 'Status'], ['lokacija', 'Lokacija'], ['brojPotrosaca', 'Potrošači']],
    fields: [
      ['serijskiBroj', 'Serijski broj', 'text', null, true], ['datumInstalacije', 'Datum instalacije', 'datetime-local', null, true], ['status', 'Status', 'text', null, true],
      ['lokacija', 'Lokacija', 'text'], ['koeficijentMnozenja', 'Koeficijent množenja', 'number'], ['komentar', 'Komentar', 'textarea'],
      ['tipoviBrojila', 'Tipovi brojila', 'multi', enumValues.tipBrojila, true], ['datumiZameneText', 'Datumi zamene (razdvojeni zarezom)', 'text'],
      ['mehanicko.poslednjaKalibracija', 'Poslednja kalibracija', 'datetime-local', null, false, 'MEHANICKO'], ['mehanicko.maxGreska', 'Maksimalna greška', 'number', null, false, 'MEHANICKO'], ['mehanicko.preciznost', 'Preciznost', 'text', null, false, 'MEHANICKO'],
      ['pametno.protokol', 'Protokol', 'select', enumValues.protokol, false, 'PAMETNO'], ['pametno.frekvencija', 'Frekvencija', 'number', null, false, 'PAMETNO'], ['pametno.isDaljinskoIskljucenje', 'Daljinsko isključenje', 'select', enumValues.daNe, false, 'PAMETNO'], ['pametno.nivoBaterije', 'Nivo baterije', 'number', null, false, 'PAMETNO'],
      ['trofazno.maxSnaga', 'Maksimalna snaga', 'number', null, false, 'TROFAZNO'], ['trofazno.mogucnostMerenjaPoZonama', 'Merenje po zonama', 'select', enumValues.daNe, false, 'TROFAZNO'], ['trofazno.ugovorenaSnaga', 'Ugovorena snaga', 'number', null, false, 'TROFAZNO'],
      ['rasvetno.vremeUkljucenja', 'Vreme uključenja', 'time', null, false, 'RASVETNO'], ['rasvetno.vremeIskljucenja', 'Vreme isključenja', 'time', null, false, 'RASVETNO'], ['rasvetno.statusSenzora', 'Status senzora', 'text', null, false, 'RASVETNO'], ['rasvetno.radnoVreme', 'Radno vreme', 'number', null, false, 'RASVETNO'],
    ],
  },
  merenja: {
    title: 'Merenja', singular: 'merenje', api: '/api/merenja', id: 'id', description: 'Očitavanja potrošnje i podaci o validaciji.',
    columns: [['id', 'ID'], ['serijskiBroj', 'Brojilo'], ['datumVremeMerenja', 'Datum i vreme'], ['potrosnjaAktivna', 'Aktivna potrošnja'], ['tipIzvora', 'Izvor'], ['isValidirano', 'Validirano']],
    fields: [
      ['serijskiBroj', 'Serijski broj brojila', 'text', null, true], ['datumVremeMerenja', 'Datum i vreme', 'datetime-local', null, true],
      ['potrosnjaAktivna', 'Aktivna potrošnja', 'number'], ['potrosnjaReaktivna', 'Reaktivna potrošnja', 'number'], ['snaga', 'Snaga', 'number'], ['napon', 'Napon', 'number'], ['struja', 'Struja', 'number'],
      ['tipMerenja', 'Tip merenja', 'text'], ['tipIzvora', 'Tip izvora', 'select', enumValues.tipIzvora], ['isValidirano', 'Validirano', 'select', enumValues.daNe, true], ['komentar', 'Komentar', 'textarea'],
    ],
  },
  racuni: {
    title: 'Računi', singular: 'račun', api: '/api/racuni', id: 'brojRacuna', description: 'Izdati računi, periodi potrošnje i naplata.',
    columns: [['brojRacuna', 'Broj računa'], ['imeIliNazivPotrosaca', 'Potrošač'], ['periodPotrosnjeOd', 'Period od'], ['periodPotrosnjeDo', 'Period do'], ['ukupanIznos', 'Ukupno'], ['status', 'Status']],
    fields: [
      ['brojRacuna', 'Broj računa', 'text', null, true], ['potrosacId', 'ID potrošača', 'number', null, true], ['merenjeId', 'ID merenja', 'number', null, true],
      ['datumIzdavanja', 'Datum izdavanja', 'date', null, true], ['rokPlacanja', 'Rok plaćanja', 'date', null, true], ['periodPotrosnjeOd', 'Period potrošnje od', 'date', null, true], ['periodPotrosnjeDo', 'Period potrošnje do', 'date', null, true],
      ['iznosBezPdv', 'Iznos bez PDV-a', 'number', null, true], ['pdv', 'PDV', 'number', null, true], ['status', 'Status', 'text', null, true], ['nacinPlacanja', 'Način plaćanja', 'text'], ['komentar', 'Komentar', 'textarea'],
    ],
  },
  kvarovi: {
    title: 'Kvarovi', singular: 'kvar', api: '/api/kvarovi', id: 'id', description: 'Prijave kvarova, prioriteti i otklanjanje.',
    columns: [['id', 'ID'], ['serijskiBroj', 'Brojilo'], ['imeIliNazivPotrosaca', 'Potrošač'], ['datumPrijave', 'Prijavljeno'], ['tipKvara', 'Tip'], ['status', 'Status'], ['prioritet', 'Prioritet']],
    fields: [
      ['serijskiBroj', 'Serijski broj brojila', 'text', null, true], ['potrosacId', 'ID potrošača', 'number', null, true], ['datumPrijave', 'Datum prijave', 'datetime-local', null, true],
      ['tipKvara', 'Tip kvara', 'text', null, true], ['opisProblema', 'Opis problema', 'textarea'], ['status', 'Status', 'select', enumValues.kvarStatus, true], ['datumOtklanjanja', 'Datum otklanjanja', 'datetime-local'],
      ['trajanjeUSatima', 'Trajanje u satima', 'number'], ['prioritet', 'Prioritet', 'select', enumValues.prioritet], ['nadlezniTim', 'Nadležni tim', 'text'], ['komentar', 'Komentar', 'textarea'],
    ],
    related: [{ title: 'Otkloni kvar', method: 'POST', path: (id) => `${id}/otkloni`, fields: [['datumOtklanjanja', 'Datum otklanjanja', 'datetime-local', null, true], ['trajanjeUSatima', 'Trajanje u satima', 'number'], ['komentar', 'Komentar', 'text']] }],
  },
  stanja: {
    title: 'Stanja mreže', singular: 'stanje mreže', api: '/api/stanja', id: 'id', description: 'Stanje mreže i energetske vrednosti po lokacijama.',
    columns: [['id', 'ID'], ['datumIVreme', 'Datum i vreme'], ['lokacija', 'Lokacija'], ['transformator', 'Transformator'], ['naponskiNivo', 'Naponski nivo'], ['status', 'Status']],
    fields: [
      ['datumIVreme', 'Datum i vreme', 'datetime-local', null, true], ['lokacija', 'Lokacija', 'text', null, true], ['naponskiNivo', 'Naponski nivo', 'number', null, true], ['status', 'Status', 'text', null, true], ['transformator', 'Transformator', 'text', null, true], ['komentar', 'Komentar', 'textarea'],
      ['ukupnaPotrosnja', 'Ukupna potrošnja', 'number', null, true], ['gubitak', 'Gubitak', 'number', null, true], ['distribuiranaEnergija', 'Distribuirana energija', 'number', null, true], ['proizvedenaEnergija', 'Proizvedena energija', 'number', null, true],
    ],
  },
}

export const navigationItems = Object.entries(resources)

export function getCurrentRoute() {
  const route = window.location.hash.replace(/^#\/?/, '')
  return resources[route] ? route : 'potrosaci'
}
